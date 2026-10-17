using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using TeachingAndLearning.NonUniformMotionVR.EditorTools;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.Tests
{
    public sealed class NumGlbTests
    {
        static byte[] MakeGlb(string json, byte[] bin)
        {
            var j = Encoding.UTF8.GetBytes(json);
            int jl = (j.Length + 3) & ~3, bl = bin != null ? (bin.Length + 3) & ~3 : 0;
            var ms = new MemoryStream();
            var w = new BinaryWriter(ms);
            w.Write(NumGlbReader.Magic); w.Write(2u); w.Write((uint)(12 + 8 + jl + (bin != null ? 8 + bl : 0)));
            w.Write((uint)jl); w.Write(NumGlbReader.ChunkJson); w.Write(j); for (int i = j.Length; i < jl; i++) w.Write((byte)' ');
            if (bin != null) { w.Write((uint)bl); w.Write(NumGlbReader.ChunkBin); w.Write(bin); for (int i = bin.Length; i < bl; i++) w.Write((byte)0); }
            return ms.ToArray();
        }

        [Test]
        public void HeaderAndChunksAreValidated()
        {
            var doc = NumGlbReader.Read(MakeGlb("{\"asset\":{\"version\":\"2.0\"}}", new byte[] { 1, 2, 3, 4 }));
            Assert.AreEqual(2u, doc.Version);
            Assert.AreEqual(4, doc.Bin.Length);
            var bad = MakeGlb("{}", null);
            bad[0] = 0;
            Assert.Throws<InvalidDataException>(() => NumGlbReader.Read(bad));
            var v1 = MakeGlb("{}", null);
            v1[4] = 1;
            Assert.Throws<InvalidDataException>(() => NumGlbReader.Read(v1));
        }

        [Test]
        public void AccessorHonoursOffsetsAndStride()
        {
            // bufferView at offset 8, stride 16; accessor offset 4; two VEC3 floats
            var bin = new byte[8 + 32];
            void F(int at, float v) { Buffer.BlockCopy(BitConverter.GetBytes(v), 0, bin, at, 4); }
            F(8 + 4, 1f); F(8 + 8, 2f); F(8 + 12, 3f);
            F(8 + 16 + 4, 4f); F(8 + 16 + 8, 5f); F(8 + 16 + 12, 6f);
            string json = "{\"bufferViews\":[{\"buffer\":0,\"byteOffset\":8,\"byteLength\":32,\"byteStride\":16}],\"accessors\":[{\"bufferView\":0,\"byteOffset\":4,\"componentType\":5126,\"count\":2,\"type\":\"VEC3\"}]}";
            var doc = NumGlbReader.Read(MakeGlb(json, bin));
            var f = NumGlbAccessorReader.ReadFloats(doc, 0, out int count, out int comps);
            Assert.AreEqual(2, count); Assert.AreEqual(3, comps);
            CollectionAssert.AreEqual(new[] { 1f, 2f, 3f, 4f, 5f, 6f }, f);
        }

        [Test]
        public void ThirtyTwoBitIndicesArePreserved()
        {
            var bin = new byte[12];
            Buffer.BlockCopy(BitConverter.GetBytes(70000u), 0, bin, 0, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(1u), 0, bin, 4, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(123456u), 0, bin, 8, 4);
            string json = "{\"bufferViews\":[{\"buffer\":0,\"byteLength\":12}],\"accessors\":[{\"bufferView\":0,\"componentType\":5125,\"count\":3,\"type\":\"SCALAR\"}]}";
            var idx = NumGlbAccessorReader.ReadIndices(NumGlbReader.Read(MakeGlb(json, bin)), 0);
            CollectionAssert.AreEqual(new[] { 70000, 1, 123456 }, idx);
        }

        [Test]
        public void MatrixAndTrsConvertTheSameWay()
        {
            // glTF TRS: translation (1,2,3), rotation 90 deg about Y, scale 2
            var q = Quaternion.AngleAxis(90f, Vector3.up); // used as glTF quaternion values
            var g = Matrix4x4.TRS(new Vector3(1, 2, 3), q, Vector3.one * 2f);
            var m = new float[16];
            for (int c = 0; c < 4; c++) for (int r = 0; r < 4; r++) m[c * 4 + r] = g[r, c];
            NumGlbMeshFactory.Decompose(NumGlbMeshFactory.ConvertMatrix(m), out var t, out var rot, out var s);
            Assert.That(Vector3.Distance(t, NumGlbMeshFactory.ConvertVector(1, 2, 3)), Is.LessThan(1e-4f));
            var expected = NumGlbMeshFactory.ConvertRotation(q.x, q.y, q.z, q.w);
            Assert.That(Quaternion.Angle(rot, expected), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(s, Vector3.one * 2f), Is.LessThan(1e-4f));
        }

        [Test]
        public void HandednessMirrorsXAndFlipsWinding()
        {
            Assert.AreEqual(new Vector3(-1, 2, 3), NumGlbMeshFactory.ConvertVector(1, 2, 3));
            var tri = new[] { 0, 1, 2, 3, 4, 5 };
            NumGlbMeshFactory.FlipWinding(tri);
            CollectionAssert.AreEqual(new[] { 0, 2, 1, 3, 5, 4 }, tri);
            // a CCW triangle facing +Z in glTF must still face +Z after mirroring X and flipping the winding
            Vector3 a = NumGlbMeshFactory.ConvertVector(0, 0, 0), b = NumGlbMeshFactory.ConvertVector(1, 0, 0), c = NumGlbMeshFactory.ConvertVector(0, 1, 0);
            // Unity's front-face normal of triangle (a, c, b) is Cross(c - a, b - a): it must still point to +Z
            var n = Vector3.Cross(c - a, b - a).normalized;
            Assert.That(Vector3.Dot(n, Vector3.forward), Is.GreaterThan(0.999f));
        }

        [Test]
        public void CourseExtractionCountsMatchTheSpecification()
        {
            var hill = AssetDatabase.LoadAssetAtPath<GameObject>(NumEditorPaths.HillPrefab);
            var helix = AssetDatabase.LoadAssetAtPath<GameObject>(NumEditorPaths.HelixPrefab);
            var loop = AssetDatabase.LoadAssetAtPath<GameObject>(NumEditorPaths.LoopPrefab);
            Assume.That(hill != null && helix != null && loop != null, "run 1 Import Allowed GLBs first");
            Assert.AreEqual(23, hill.transform.childCount);
            Assert.AreEqual(132, helix.transform.childCount);
            Assert.AreEqual(18, loop.transform.childCount);
            var ids = new HashSet<int>();
            foreach (Transform c in hill.transform) ids.Add(NumGlbPrefabBuilder.NodeIndexOf(c.name));
            Assert.IsFalse(ids.Contains(763), "outlier 763 must be excluded");
            Assert.IsTrue(ids.SetEquals(NumGlbCourseExtractor.Hill.expectedIndices));
        }

        [Test]
        public void AttributionDocumentNamesBothModels()
        {
            var list = new List<Dictionary<string, string>>
            {
                new Dictionary<string, string> { { "title", "Roller coaster cart" }, { "author", "SuperSnazzyBear" }, { "license", "CC-BY-4.0" }, { "source", "s1" } },
                new Dictionary<string, string> { { "title", "Roller Coaster pack" }, { "author", "Cihan" }, { "license", "CC-BY-4.0" }, { "source", "s2" } }
            };
            string md = NumGlbImportMenu.AttributionMarkdown(list);
            StringAssert.Contains("Roller coaster cart", md);
            StringAssert.Contains("SuperSnazzyBear", md);
            StringAssert.Contains("Cihan", md);
            StringAssert.Contains("CC-BY-4.0", md);
        }
    }
}