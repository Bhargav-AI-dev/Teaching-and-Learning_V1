using System.IO;
using System.Text;

namespace TeachingAndLearning.AccelerationRetardation.Tests
{
    /// <summary>Builds tiny in-memory GLB containers for converter tests.</summary>
    internal static class ArTestGlb
    {
        public static byte[] Build(string json, byte[] bin, uint version = 2, int lengthDelta = 0, uint magic = 0x46546C67)
        {
            byte[] j = Encoding.UTF8.GetBytes(json);
            int jPad = (4 - j.Length % 4) % 4;
            int bPad = (4 - bin.Length % 4) % 4;
            int total = 12 + 8 + j.Length + jPad + 8 + bin.Length + bPad;
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write(magic); w.Write(version); w.Write((uint)(total + lengthDelta));
                w.Write((uint)(j.Length + jPad)); w.Write((uint)0x4E4F534A); w.Write(j); for (int i = 0; i < jPad; i++) w.Write((byte)0x20);
                w.Write((uint)(bin.Length + bPad)); w.Write((uint)0x004E4942); w.Write(bin); for (int i = 0; i < bPad; i++) w.Write((byte)0);
                return ms.ToArray();
            }
        }

        /// <summary>One triangle: normalised SHORT positions with an 8-byte stride (2 padding bytes), normalised SHORT normals, USHORT indices.</summary>
        public static byte[] TriangleBin(short[][] positions, short[][] normals, ushort[] indices, out int posOffset, out int nrmOffset, out int idxOffset)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write((ushort)0xBEEF); w.Write((ushort)0xBEEF); // 4 junk bytes: a non-zero buffer-view offset must be honoured
                posOffset = (int)ms.Position;
                foreach (var p in positions) { w.Write(p[0]); w.Write(p[1]); w.Write(p[2]); w.Write((short)0x7777); }
                nrmOffset = (int)ms.Position;
                foreach (var n in normals) { w.Write(n[0]); w.Write(n[1]); w.Write(n[2]); w.Write((short)0); }
                idxOffset = (int)ms.Position;
                foreach (var i in indices) w.Write(i);
                return ms.ToArray();
            }
        }

        public static string TriangleJson(int posOffset, int nrmOffset, int idxOffset, int vertexCount, int indexCount, bool withSceneProperty, int accessorByteOffset = 0)
        {
            string scene = withSceneProperty ? "\"scene\":0," : string.Empty;
            return "{\"asset\":{\"generator\":\"unit-test\",\"version\":\"2.0\"}," + scene
                + "\"extensionsUsed\":[\"KHR_mesh_quantization\"],\"extensionsRequired\":[\"KHR_mesh_quantization\"],"
                + "\"scenes\":[{\"name\":\"S\",\"nodes\":[0]}],"
                + "\"nodes\":[{\"name\":\"root\",\"translation\":[1,2,3],\"rotation\":[0,0.7071068,0,0.7071068],\"scale\":[2,2,2],\"children\":[1]},{\"name\":\"tri\",\"mesh\":0}],"
                + "\"meshes\":[{\"name\":\"m\",\"primitives\":[{\"attributes\":{\"POSITION\":0,\"NORMAL\":1},\"indices\":2,\"material\":0,\"mode\":4}]}],"
                + "\"materials\":[{\"name\":\"red\",\"pbrMetallicRoughness\":{\"baseColorFactor\":[0.74,0.14,0.12,1],\"roughnessFactor\":0.6,\"metallicFactor\":0}}],"
                + "\"accessors\":[{\"bufferView\":0,\"byteOffset\":" + accessorByteOffset + ",\"componentType\":5122,\"normalized\":true,\"count\":" + vertexCount + ",\"type\":\"VEC3\"},"
                + "{\"bufferView\":1,\"componentType\":5122,\"normalized\":true,\"count\":" + vertexCount + ",\"type\":\"VEC3\"},"
                + "{\"bufferView\":2,\"componentType\":5123,\"count\":" + indexCount + ",\"type\":\"SCALAR\"}],"
                + "\"bufferViews\":[{\"buffer\":0,\"byteOffset\":" + posOffset + ",\"byteLength\":" + (vertexCount * 8 + accessorByteOffset) + ",\"byteStride\":8},"
                + "{\"buffer\":0,\"byteOffset\":" + nrmOffset + ",\"byteLength\":" + (vertexCount * 8) + ",\"byteStride\":8},"
                + "{\"buffer\":0,\"byteOffset\":" + idxOffset + ",\"byteLength\":" + (indexCount * 2) + "}],"
                + "\"buffers\":[{\"byteLength\":256}]}";
        }
    }
}
