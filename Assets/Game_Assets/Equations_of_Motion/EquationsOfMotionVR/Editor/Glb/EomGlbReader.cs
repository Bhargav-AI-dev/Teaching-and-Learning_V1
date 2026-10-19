using System;
using System.Text;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>GLB 2.0 container: 12-byte header (magic, version, length), JSON chunk first, then the BIN chunk.</summary>
    public static class EomGlbReader
    {
        public const uint Magic = 0x46546C67;
        public const uint ChunkJson = 0x4E4F534A;
        public const uint ChunkBin = 0x004E4942;

        public sealed class Container { public uint Version; public uint Length; public string Json; public byte[] Bin; }

        public static Container Read(byte[] data)
        {
            if (data == null || data.Length < 20) throw new EomGlbFormatException("GLB is shorter than a header plus one chunk header");
            if (BitConverter.ToUInt32(data, 0) != Magic) throw new EomGlbFormatException("GLB magic is not 'glTF'");
            uint version = BitConverter.ToUInt32(data, 4);
            if (version != 2) throw new EomGlbFormatException("only GLB version 2 is supported, found " + version);
            uint length = BitConverter.ToUInt32(data, 8);
            if (length != (uint)data.Length) throw new EomGlbFormatException("GLB header length " + length + " does not match the byte count " + data.Length);
            var c = new Container { Version = version, Length = length };
            int offset = 12;
            bool first = true;
            while (offset + 8 <= data.Length)
            {
                uint chunkLength = BitConverter.ToUInt32(data, offset);
                uint chunkType = BitConverter.ToUInt32(data, offset + 4);
                int start = offset + 8;
                if (chunkLength > (uint)(data.Length - start)) throw new EomGlbFormatException("chunk length runs past the end of the file");
                if (first && chunkType != ChunkJson) throw new EomGlbFormatException("the first chunk must be JSON");
                if (chunkType == ChunkJson && c.Json == null) c.Json = Encoding.UTF8.GetString(data, start, (int)chunkLength).TrimEnd('\0', ' ');
                else if (chunkType == ChunkBin && c.Bin == null)
                {
                    c.Bin = new byte[chunkLength];
                    Buffer.BlockCopy(data, start, c.Bin, 0, (int)chunkLength);
                }
                first = false;
                offset = start + (int)((chunkLength + 3u) & ~3u);
            }
            if (c.Json == null) throw new EomGlbFormatException("GLB has no JSON chunk");
            return c;
        }

        /// <summary>Reads and parses a GLB file into a document with its BIN chunk attached.</summary>
        public static EomGlbDocument Load(byte[] data)
        {
            var c = Read(data);
            var doc = EomGlbJsonParser.Parse(c.Json);
            doc.Bin = c.Bin;
            return doc;
        }
    }
}