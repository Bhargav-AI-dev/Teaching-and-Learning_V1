using NUnit.Framework;
using TeachingAndLearning.AccelerationRetardation.EditorTools;

namespace TeachingAndLearning.AccelerationRetardation.Tests
{
    public sealed class ArGlbQuantizationTests
    {
        static ArGlbDocument TriangleDoc(bool withScene, out int po)
        {
            int no, io;
            var bin = ArTestGlb.TriangleBin(
                new[] { new short[] { 32767, -32768, 0 }, new short[] { -32767, 16384, -16384 }, new short[] { 0, 0, 8192 } },
                new[] { new short[] { 0, 32767, 0 }, new short[] { 0, 0, -32768 }, new short[] { 32767, 0, 0 } },
                new ushort[] { 2, 0, 1 }, out po, out no, out io);
            var glb = ArTestGlb.Build(ArTestGlb.TriangleJson(po, no, io, 3, 3, withScene), bin);
            return ArGlbJsonParser.Parse(ArGlbBinaryReader.Read(glb));
        }

        [Test]
        public void NormalisedSignedShort_DecodesPerTheGltfRule()
        {
            Assert.AreEqual(1f, ArGlbAccessorDecoder.DecodeNormalised(ArGlbAccessorDecoder.Short, 32767), 0f);
            Assert.AreEqual(-1f, ArGlbAccessorDecoder.DecodeNormalised(ArGlbAccessorDecoder.Short, -32767), 0f);
            Assert.AreEqual(-1f, ArGlbAccessorDecoder.DecodeNormalised(ArGlbAccessorDecoder.Short, -32768), 0f, "-32768 clamps to -1");
            Assert.AreEqual(0f, ArGlbAccessorDecoder.DecodeNormalised(ArGlbAccessorDecoder.Short, 0), 0f);
            Assert.AreEqual(16384f / 32767f, ArGlbAccessorDecoder.DecodeNormalised(ArGlbAccessorDecoder.Short, 16384), 1e-7f);
            Assert.AreEqual(1f, ArGlbAccessorDecoder.DecodeNormalised(ArGlbAccessorDecoder.UnsignedShort, 65535), 0f);
            Assert.AreEqual(1f, ArGlbAccessorDecoder.DecodeNormalised(ArGlbAccessorDecoder.UnsignedByte, 255), 0f);
            Assert.AreEqual(-1f, ArGlbAccessorDecoder.DecodeNormalised(ArGlbAccessorDecoder.Byte, -128), 0f);
        }

        [Test]
        public void Positions_HonourBufferViewOffset_AccessorOffset_AndByteStride()
        {
            int po;
            var doc = TriangleDoc(true, out po);
            int comps;
            var pos = ArGlbAccessorDecoder.ReadFloats(doc, 0, out comps);
            Assert.AreEqual(3, comps);
            Assert.AreEqual(9, pos.Length);
            Assert.AreEqual(1f, pos[0], 0f);
            Assert.AreEqual(-1f, pos[1], 0f);
            Assert.AreEqual(0f, pos[2], 0f);
            Assert.AreEqual(-1f, pos[3], 0f);
            Assert.AreEqual(16384f / 32767f, pos[4], 1e-7f);
            Assert.AreEqual(-16384f / 32767f, pos[5], 1e-7f);
            Assert.AreEqual(0f, pos[6], 0f);
            Assert.AreEqual(8192f / 32767f, pos[8], 1e-7f);
        }

        [Test]
        public void AccessorByteOffset_IsAdded_ToTheBufferViewOffset()
        {
            int po, no, io;
            var bin = ArTestGlb.TriangleBin(
                new[] { new short[] { 100, 200, 300 }, new short[] { 1, 2, 3 }, new short[] { 4, 5, 6 } },
                new[] { new short[] { 0, 0, 0 }, new short[] { 0, 0, 0 }, new short[] { 0, 0, 0 } },
                new ushort[] { 0, 1, 2 }, out po, out no, out io);
            string json = ArTestGlb.TriangleJson(po, no, io, 2, 3, true, 8);
            var doc = ArGlbJsonParser.Parse(ArGlbBinaryReader.Read(ArTestGlb.Build(json, bin)));
            int comps;
            var pos = ArGlbAccessorDecoder.ReadFloats(doc, 0, out comps);
            Assert.AreEqual(1f / 32767f, pos[0], 1e-9f);
            Assert.AreEqual(6f / 32767f, pos[5], 1e-9f);
        }

        [Test]
        public void UnsignedShortIndices_AreDecoded()
        {
            int po;
            var doc = TriangleDoc(true, out po);
            CollectionAssert.AreEqual(new[] { 2, 0, 1 }, ArGlbAccessorDecoder.ReadIndices(doc, 2));
        }

        [Test]
        public void KhrMeshQuantization_IsAccepted_AndOtherRequiredExtensionsAreRejected()
        {
            int po;
            var doc = TriangleDoc(true, out po);
            CollectionAssert.Contains(doc.ExtensionsRequired, "KHR_mesh_quantization");
            string json = "{\"asset\":{\"version\":\"2.0\"},\"extensionsRequired\":[\"KHR_draco_mesh_compression\"],\"scenes\":[{\"nodes\":[]}]}";
            Assert.Throws<ArGlbException>(() => ArGlbJsonParser.ParseJson(json));
        }

        [Test]
        public void SceneIndex_FallsBackToZero_WhenThePropertyIsMissing()
        {
            int po;
            var missing = TriangleDoc(false, out po);
            Assert.IsTrue(missing.SceneIndexWasMissing);
            Assert.AreEqual(0, missing.EffectiveSceneIndex);
            var present = TriangleDoc(true, out po);
            Assert.IsFalse(present.SceneIndexWasMissing);
            Assert.AreEqual(0, present.EffectiveSceneIndex);
        }

        [Test]
        public void Container_RejectsBadMagic_Version_AndLength()
        {
            var bin = new byte[16];
            string json = "{\"asset\":{\"version\":\"2.0\"},\"scenes\":[{\"nodes\":[]}]}";
            Assert.DoesNotThrow(() => ArGlbBinaryReader.Read(ArTestGlb.Build(json, bin)));
            Assert.Throws<ArGlbException>(() => ArGlbBinaryReader.Read(ArTestGlb.Build(json, bin, magic: 0x12345678)));
            Assert.Throws<ArGlbException>(() => ArGlbBinaryReader.Read(ArTestGlb.Build(json, bin, version: 1)));
            Assert.Throws<ArGlbException>(() => ArGlbBinaryReader.Read(ArTestGlb.Build(json, bin, lengthDelta: 4)));
            Assert.Throws<ArGlbException>(() => ArGlbBinaryReader.Read(new byte[8]));
        }

        [Test]
        public void Decoder_RejectsUnsupportedAndOutOfRangeData()
        {
            int po;
            var doc = TriangleDoc(true, out po);
            doc.Accessors[0].Type = "MAT4";
            int c;
            Assert.Throws<ArGlbException>(() => ArGlbAccessorDecoder.ReadFloats(doc, 0, out c));
            doc.Accessors[0].Type = "VEC3";
            doc.Accessors[0].Count = 100000;
            Assert.Throws<ArGlbException>(() => ArGlbAccessorDecoder.ReadFloats(doc, 0, out c));
            doc.Accessors[0].Count = 3;
            doc.Accessors[0].Sparse = true;
            Assert.Throws<ArGlbException>(() => ArGlbAccessorDecoder.ReadFloats(doc, 0, out c));
        }
    }
}
