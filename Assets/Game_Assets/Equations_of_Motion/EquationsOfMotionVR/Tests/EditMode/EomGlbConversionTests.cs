using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using TeachingAndLearning.EquationsOfMotion.EditorTools;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    public sealed class EomGlbConversionTests
    {
        /// <summary>One triangle: interleaved POSITION/NORMAL/TANGENT/UV (stride 48) after 8 junk bytes, UInt32 indices in a second view.</summary>
        static byte[] Glb(string extraRoot = "", bool badLength = false)
        {
            var bin = new MemoryStream(); var w = new BinaryWriter(bin);
            w.Write(0xDEADBEEF); w.Write(0xDEADBEEF);
            float[][] pos = { new[] { 0f, 0f, 0f }, new[] { 1f, 0f, 0f }, new[] { 0f, 1f, 0f } };
            float[][] uv = { new[] { 0f, 0f }, new[] { 1f, 0f }, new[] { 0f, 1f } };
            for (int i = 0; i < 3; i++)
            {
                foreach (var f in pos[i]) w.Write(f);
                w.Write(0f); w.Write(0f); w.Write(1f);
                w.Write(1f); w.Write(0f); w.Write(0f); w.Write(1f);
                foreach (var f in uv[i]) w.Write(f);
            }
            w.Write(0u); w.Write(1u); w.Write(2u);
            var binBytes = bin.ToArray();
            string json = "{\"asset\":{\"version\":\"2.0\",\"extras\":{\"title\":\"T\",\"author\":\"A\"}}" + extraRoot + ",\"scene\":0,\"scenes\":[{\"nodes\":[0]}]," +
                "\"nodes\":[{\"mesh\":0,\"translation\":[1,0,0]}]," +
                "\"meshes\":[{\"primitives\":[{\"attributes\":{\"POSITION\":0,\"NORMAL\":1,\"TANGENT\":2,\"TEXCOORD_0\":3},\"indices\":4}]}]," +
                "\"accessors\":[{\"bufferView\":0,\"byteOffset\":0,\"componentType\":5126,\"count\":3,\"type\":\"VEC3\"}," +
                "{\"bufferView\":0,\"byteOffset\":12,\"componentType\":5126,\"count\":3,\"type\":\"VEC3\"}," +
                "{\"bufferView\":0,\"byteOffset\":24,\"componentType\":5126,\"count\":3,\"type\":\"VEC4\"}," +
                "{\"bufferView\":0,\"byteOffset\":40,\"componentType\":5126,\"count\":3,\"type\":\"VEC2\"}," +
                "{\"bufferView\":1,\"componentType\":5125,\"count\":3,\"type\":\"SCALAR\"}]," +
                "\"bufferViews\":[{\"buffer\":0,\"byteOffset\":8,\"byteLength\":144,\"byteStride\":48},{\"buffer\":0,\"byteOffset\":152,\"byteLength\":12}]," +
                "\"buffers\":[{\"byteLength\":" + binBytes.Length + "}]}";
            var j = Encoding.UTF8.GetBytes(json);
            int jp = (j.Length + 3) & ~3, bp = (binBytes.Length + 3) & ~3;
            var o = new MemoryStream(); var g = new BinaryWriter(o);
            int total = 12 + 8 + jp + 8 + bp;
            g.Write(0x46546C67u); g.Write(2u); g.Write((uint)(badLength ? total + 4 : total));
            g.Write((uint)jp); g.Write(0x4E4F534Au); g.Write(j); for (int i = j.Length; i < jp; i++) g.Write((byte)0x20);
            g.Write((uint)bp); g.Write(0x004E4942u); g.Write(binBytes); for (int i = binBytes.Length; i < bp; i++) g.Write((byte)0);
            return o.ToArray();
        }

        [Test]
        public void Converts_OffsetsStrides_Handedness_Uv_Tangent()
        {
            var doc = EomGlbReader.Load(Glb());
            Assert.AreEqual("T", doc.Title);
            var inst = EomGlbMeshBuilder.Flatten(doc);
            Assert.AreEqual(1, inst.Count);
            var d = EomGlbMeshBuilder.Build(doc, doc.Meshes[0].Primitives[0], inst[0].World, "t");
            Assert.AreEqual(new Vector3(-1f, 0f, 0f), d.Positions[0], "translation then X mirrored");
            Assert.AreEqual(new Vector3(-2f, 0f, 0f), d.Positions[1]);
            Assert.AreEqual(new Vector3(-1f, 1f, 0f), d.Positions[2]);
            CollectionAssert.AreEqual(new[] { 0, 2, 1 }, d.Indices, "winding reversed by the mirror");
            Assert.AreEqual(1f, d.Normals[0].z, 1e-6f);
            Assert.AreEqual(-1f, d.Tangents[0].x, 1e-6f);
            Assert.AreEqual(1f, d.Tangents[0].w, 1e-6f, "mirror and V flip cancel: handedness sign kept");
            Assert.AreEqual(new Vector2(0f, 0f), d.Uv[2], "V flipped");
            Assert.AreEqual(new Vector2(1f, 1f), d.Uv[1]);
            var mesh = EomGlbMeshBuilder.ToMesh(d, "t");
            Assert.AreEqual(3, mesh.vertexCount);
            UnityEngine.Object.DestroyImmediate(mesh);
        }

        [Test]
        public void UInt32Indices_AreRead()
        {
            var doc = EomGlbReader.Load(Glb());
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, EomGlbAccessorReader.ReadIndices(doc, 4));
            Assert.AreEqual(5125, doc.Accessors[4].ComponentType);
        }

        [Test]
        public void LargeMeshes_UseUInt32IndexFormat()
        {
            var d = new EomGlbMeshData { Positions = new Vector3[70000], Indices = new[] { 0, 1, 69999 } };
            var m = EomGlbMeshBuilder.ToMesh(d, "big");
            Assert.AreEqual(UnityEngine.Rendering.IndexFormat.UInt32, m.indexFormat);
            UnityEngine.Object.DestroyImmediate(m);
        }

        [Test] public void HeaderLengthMismatch_Throws() { Assert.Throws<EomGlbFormatException>(() => EomGlbReader.Load(Glb("", true))); }

        [Test]
        public void UnsupportedRequiredExtension_Throws()
        {
            Assert.Throws<EomGlbFormatException>(() => EomGlbReader.Load(Glb(",\"extensionsRequired\":[\"KHR_draco_mesh_compression\"]")));
            Assert.DoesNotThrow(() => EomGlbReader.Load(Glb(",\"extensionsRequired\":[\"KHR_materials_emissive_strength\"]")));
        }

        [Test]
        public void MetallicRoughness_ToUrpMask_Channels()
        {
            var o = EomGlbTextureBuilder.ConvertMetallicRoughness(new[] { new Color32(10, 64, 255, 255) }, new[] { new Color32(128, 0, 0, 255) }, 1f, 1f);
            Assert.AreEqual(255, o[0].r, "metallic from blue");
            Assert.AreEqual(128, o[0].g, "occlusion from red");
            Assert.AreEqual(191, o[0].a, "smoothness = 1 - roughness(green)");
        }

        [Test]
        public void ConverterRefuses_FilesOutsideInventory()
        {
            Assert.IsFalse(EomGlbPrefabBuilder.IsPermitted("Assets/Other/model.glb"));
            Assert.IsTrue(EomGlbPrefabBuilder.IsPermitted(EomEditorPaths.BlasterGlb));
            Assert.Throws<EomGlbFormatException>(() => EomGlbPrefabBuilder.Build("Assets/Other/model.glb", "x"));
        }

        [Test]
        public void CubeColourClassification()
        {
            Assert.AreEqual(EomCubeVisualExtractor.CubeColor.Red, EomCubeVisualExtractor.Classify(new Color(0.9f, 0.1f, 0.1f)));
            Assert.AreEqual(EomCubeVisualExtractor.CubeColor.Blue, EomCubeVisualExtractor.Classify(new Color(0.1f, 0.2f, 0.9f)));
            Assert.AreEqual(EomCubeVisualExtractor.CubeColor.Purple, EomCubeVisualExtractor.Classify(new Color(0.55f, 0.1f, 0.85f)));
        }
    }
}