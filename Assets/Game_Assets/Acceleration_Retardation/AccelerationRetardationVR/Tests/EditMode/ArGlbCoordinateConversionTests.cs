using System.IO;
using NUnit.Framework;
using TeachingAndLearning.AccelerationRetardation.EditorTools;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.Tests
{
    public sealed class ArGlbCoordinateConversionTests
    {
        static readonly Matrix4x4 R = Matrix4x4.Scale(new Vector3(1f, 1f, -1f));

        [Test]
        public void Position_And_Normal_ReflectZ()
        {
            Assert.AreEqual(new Vector3(1f, 2f, -3f), ArGlbCoordinateConverter.Position(new Vector3(1f, 2f, 3f)));
            Assert.AreEqual(new Vector3(0f, 1f, -1f), ArGlbCoordinateConverter.Normal(new Vector3(0f, 1f, 1f)));
            Assert.AreEqual(new Vector3(4f, 5f, -6f), ArGlbCoordinateConverter.Translation(new Vector3(4f, 5f, 6f)));
        }

        [Test]
        public void Rotation_IsConjugatedByTheReflection()
        {
            var rng = new System.Random(7);
            for (int i = 0; i < 40; i++)
            {
                var q = new Quaternion((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() + 0.1f);
                q.Normalize();
                var v = new Vector3((float)rng.NextDouble() * 4f - 2f, (float)rng.NextDouble() * 4f - 2f, (float)rng.NextDouble() * 4f - 2f);
                Vector3 expected = R.MultiplyVector(q * v);
                Vector3 actual = ArGlbCoordinateConverter.Rotation(q) * R.MultiplyVector(v);
                Assert.AreEqual(0f, (expected - actual).magnitude, 1e-5f);
            }
        }

        [Test]
        public void TriangleWinding_IsReversed_SoFrontFacesStayFrontFaces()
        {
            var a = new Vector3(0, 0, 0); var b = new Vector3(1, 0, 0); var c = new Vector3(0, 1, 0);
            Vector3 gltfNormal = Vector3.Cross(b - a, c - a);
            Assert.AreEqual(1f, Mathf.Sign(gltfNormal.z));
            var idx = new[] { 0, 1, 2 };
            ArGlbCoordinateConverter.FlipWinding(idx);
            CollectionAssert.AreEqual(new[] { 0, 2, 1 }, idx);
            var v = new[] { ArGlbCoordinateConverter.Position(a), ArGlbCoordinateConverter.Position(b), ArGlbCoordinateConverter.Position(c) };
            Vector3 unityNormal = Vector3.Cross(v[idx[1]] - v[idx[0]], v[idx[2]] - v[idx[0]]);
            Vector3 reflected = ArGlbCoordinateConverter.Normal(gltfNormal);
            Assert.AreEqual(Mathf.Sign(reflected.z), Mathf.Sign(unityNormal.z));
            Assert.AreEqual(0f, Vector3.Cross(reflected.normalized, unityNormal.normalized).magnitude, 1e-6f);
        }

        [Test]
        public void NodeTransform_Trs_IsConverted()
        {
            var node = new ArGlbDocument.Node { Translation = new[] { 1f, 2f, 3f }, Rotation = new[] { 0f, 0.7071068f, 0f, 0.7071068f }, Scale = new[] { 2f, 3f, 4f } };
            Vector3 p; Quaternion r; Vector3 s;
            ArGlbCoordinateConverter.ConvertNodeTransform(node, out p, out r, out s);
            Assert.AreEqual(new Vector3(1f, 2f, -3f), p);
            Assert.AreEqual(new Vector3(2f, 3f, 4f), s);
            Assert.AreEqual(-0.0f, r.x, 1e-6f); Assert.AreEqual(-0.7071068f, r.y, 1e-6f); Assert.AreEqual(0f, r.z, 1e-6f); Assert.AreEqual(0.7071068f, r.w, 1e-6f);
        }

        [Test]
        public void NodeTransform_Matrix_MatchesTrs()
        {
            var m = new float[] { 2, 0, 0, 0, 0, 2, 0, 0, 0, 0, 2, 0, 1, 2, 3, 1 };
            var node = new ArGlbDocument.Node { HasMatrix = true, Matrix = m };
            Vector3 p; Quaternion r; Vector3 s;
            ArGlbCoordinateConverter.ConvertNodeTransform(node, out p, out r, out s);
            Assert.AreEqual(1f, p.x, 1e-6f); Assert.AreEqual(2f, p.y, 1e-6f); Assert.AreEqual(-3f, p.z, 1e-6f);
            Assert.AreEqual(2f, s.x, 1e-6f); Assert.AreEqual(2f, s.y, 1e-6f); Assert.AreEqual(2f, s.z, 1e-6f);
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, r), 1e-3f);
        }

        [Test]
        public void ConvertedMesh_HasReflectedVerticesAndFlippedTriangle()
        {
            int po, no, io;
            var bin = ArTestGlb.TriangleBin(
                new[] { new short[] { 0, 0, 16384 }, new short[] { 32767, 0, 16384 }, new short[] { 0, 32767, 16384 } },
                new[] { new short[] { 0, 0, 32767 }, new short[] { 0, 0, 32767 }, new short[] { 0, 0, 32767 } },
                new ushort[] { 0, 1, 2 }, out po, out no, out io);
            var glb = ArTestGlb.Build(ArTestGlb.TriangleJson(po, no, io, 3, 3, true), bin);
            var doc = ArGlbJsonParser.Parse(ArGlbBinaryReader.Read(glb));
            var mesh = ArGlbPrefabBuilder.BuildMesh(doc, doc.Meshes[0], "t");
            try
            {
                var v = mesh.vertices; var t = mesh.triangles; var n = mesh.normals;
                Assert.AreEqual(3, v.Length);
                Assert.AreEqual(-16384f / 32767f, v[0].z, 1e-6f, "Z reflected");
                Assert.AreEqual(-1f, n[0].z, 1e-6f, "normal Z reflected");
                CollectionAssert.AreEqual(new[] { 0, 2, 1 }, t, "winding reversed");
                Vector3 face = Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]);
                Assert.Greater(Vector3.Dot(face.normalized, n[0]), 0.99f, "front face agrees with the normal");
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void SourceModel_Converts_WithTheExpectedStructure_AndStaysByteIdentical()
        {
            string path = ArEditorPaths.Absolute(ArEditorPaths.SourceGlb);
            Assume.That(File.Exists(path), "source model not present in this project copy");
            var bytes = File.ReadAllBytes(path);
            Assert.AreEqual(1965228, bytes.Length);
            Assert.AreEqual(ArEditorPaths.SourceGlbSha256, ArSourceAssetManifest.Sha256Hex(bytes));
            var doc = ArGlbJsonParser.Parse(ArGlbBinaryReader.Read(bytes));
            Assert.AreEqual("3dassets.dev ingest", doc.Generator);
            Assert.AreEqual(1287, doc.Nodes.Count);
            Assert.AreEqual(395, doc.Meshes.Count);
            Assert.AreEqual(10, doc.Materials.Count);
            Assert.AreEqual(1, doc.Scenes.Count);
            Assert.AreEqual("Launch Complex Pad and Yard", doc.Scenes[0].Name);
            Assert.IsTrue(doc.SceneIndexWasMissing, "the optional default scene property is absent");
            Assert.AreEqual(0, doc.EffectiveSceneIndex, "importer falls back to scene index 0");
            CollectionAssert.Contains(doc.ExtensionsUsed, "KHR_mesh_quantization");
            Assert.AreEqual("launch-complex-pad-and-yard", doc.Nodes[0].Name);
            Assert.AreEqual("122-first-stage-core", doc.Nodes[466].Name);
            Assert.AreEqual("201-grid-fin-set", doc.Nodes[971].Name);
        }
    }
}
