using System;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Resolves buffer views (byte offset, length, stride) inside the BIN chunk.</summary>
    public static class NumGlbBufferReader
    {
        public struct View
        {
            public int offset;
            public int length;
            public int stride;
        }

        public static View GetView(NumGlbDocument doc, int index)
        {
            var bv = NumGlbJson.O(doc.BufferViews[index]);
            int buffer = NumGlbJson.Int(bv, "buffer", 0);
            if (buffer != 0) throw new NotSupportedException("only the GLB BIN buffer (0) is supported");
            var v = new View
            {
                offset = NumGlbJson.Int(bv, "byteOffset", 0),
                length = NumGlbJson.Int(bv, "byteLength", 0),
                stride = NumGlbJson.Int(bv, "byteStride", 0)
            };
            if (doc.Bin == null || v.offset + v.length > doc.Bin.Length) throw new IndexOutOfRangeException("buffer view " + index + " outside BIN chunk");
            return v;
        }

        public static byte[] Slice(NumGlbDocument doc, int viewIndex)
        {
            var v = GetView(doc, viewIndex);
            var r = new byte[v.length];
            Buffer.BlockCopy(doc.Bin, v.offset, r, 0, v.length);
            return r;
        }
    }
}