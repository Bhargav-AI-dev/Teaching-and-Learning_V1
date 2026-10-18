using System;
using System.Text;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>Reads and validates the GLB 2.0 container: magic, version, total length, JSON chunk and BIN chunk.</summary>
    public static class ArGlbBinaryReader
    {
        public const uint Magic = 0x46546C67;       // "glTF"
        public const uint ChunkJson = 0x4E4F534A;   // "JSON"
        public const uint ChunkBin = 0x004E4942;    // "BIN\0"

        public sealed class Container
        {
            public uint Version;
            public uint DeclaredLength;
            public string Json;
            public byte[] Bin;
        }

        public static Container Read(byte[] data)
        {
            if (data == null) throw new ArGlbException("GLB data is null");
            if (data.Length < 20) throw new ArGlbException("GLB is shorter than the 12-byte header plus one chunk header");
            uint magic = BitConverter.ToUInt32(data, 0);
            if (magic != Magic) throw new ArGlbException("GLB magic is not 'glTF'");
            uint version = BitConverter.ToUInt32(data, 4);
            if (version != 2) throw new ArGlbException("only GLB version 2 is supported, found " + version);
            uint length = BitConverter.ToUInt32(data, 8);
            if (length != (uint)data.Length) throw new ArGlbException("GLB header length " + length + " does not match the byte count " + data.Length);

            var c = new Container { Version = version, DeclaredLength = length };
            int offset = 12;
            bool haveJson = false, haveBin = false;
            while (offset + 8 <= data.Length)
            {
                uint chunkLength = BitConverter.ToUInt32(data, offset);
                uint chunkType = BitConverter.ToUInt32(data, offset + 4);
                int start = offset + 8;
                if (chunkLength > (uint)(data.Length - start)) throw new ArGlbException("chunk length runs past the end of the file");
                if (chunkType == ChunkJson && !haveJson)
                {
                    if (offset != 12) throw new ArGlbException("the JSON chunk must be the first chunk");
                    c.Json = Encoding.UTF8.GetString(data, start, (int)chunkLength).TrimEnd('\0', ' ');
                    haveJson = true;
                }
                else if (chunkType == ChunkBin && !haveBin)
                {
                    c.Bin = new byte[chunkLength];
                    Buffer.BlockCopy(data, start, c.Bin, 0, (int)chunkLength);
                    haveBin = true;
                }
                offset = start + (int)((chunkLength + 3u) & ~3u);
            }
            if (!haveJson) throw new ArGlbException("GLB has no JSON chunk");
            if (!haveBin) throw new ArGlbException("GLB has no BIN chunk");
            return c;
        }
    }
}
