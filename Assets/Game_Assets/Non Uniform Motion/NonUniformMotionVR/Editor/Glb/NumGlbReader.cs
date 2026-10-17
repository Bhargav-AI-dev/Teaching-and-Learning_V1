using System;
using System.IO;
using System.Text;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Reads a binary glTF 2.0 container: 12-byte header, JSON chunk, optional BIN chunk. Read-only.</summary>
    public static class NumGlbReader
    {
        public const uint Magic = 0x46546C67;     // "glTF"
        public const uint ChunkJson = 0x4E4F534A; // "JSON"
        public const uint ChunkBin = 0x004E4942;  // "BIN\0"

        public static NumGlbDocument ReadFile(string path)
        {
            byte[] bytes;
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)) // never opened for writing
            {
                bytes = new byte[fs.Length];
                int read = 0;
                while (read < bytes.Length) { int n = fs.Read(bytes, read, bytes.Length - read); if (n <= 0) break; read += n; }
            }
            var doc = Read(bytes);
            doc.SourcePath = path;
            return doc;
        }

        public static NumGlbDocument Read(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 20) throw new InvalidDataException("GLB too short");
            uint magic = BitConverter.ToUInt32(bytes, 0);
            uint version = BitConverter.ToUInt32(bytes, 4);
            uint length = BitConverter.ToUInt32(bytes, 8);
            if (magic != Magic) throw new InvalidDataException("not a GLB (bad magic)");
            if (version != 2) throw new InvalidDataException("unsupported GLB version " + version);
            if (length > bytes.Length) throw new InvalidDataException($"declared length {length} exceeds file size {bytes.Length}");
            var doc = new NumGlbDocument { Version = version, DeclaredLength = length };
            int offset = 12;
            bool jsonSeen = false;
            while (offset + 8 <= length)
            {
                int chunkLength = (int)BitConverter.ToUInt32(bytes, offset);
                uint type = BitConverter.ToUInt32(bytes, offset + 4);
                int data = offset + 8;
                if (chunkLength < 0 || data + chunkLength > length) throw new InvalidDataException("chunk overruns file");
                if (type == ChunkJson)
                {
                    string json = Encoding.UTF8.GetString(bytes, data, chunkLength).TrimEnd(' ', '\0');
                    doc.Json = NumGlbJson.O(NumGlbJson.Parse(json));
                    jsonSeen = true;
                }
                else if (type == ChunkBin && doc.Bin == null)
                {
                    doc.Bin = new byte[chunkLength];
                    Buffer.BlockCopy(bytes, data, doc.Bin, 0, chunkLength);
                }
                offset = data + ((chunkLength + 3) & ~3);
            }
            if (!jsonSeen || doc.Json == null) throw new InvalidDataException("GLB has no JSON chunk");
            return doc;
        }
    }
}