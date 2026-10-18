using System;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>
    /// Decodes accessors honouring accessor and buffer-view byte offsets and byte stride. Supports SCALAR/VEC2/VEC3/VEC4
    /// and the component types used by the source (KHR_mesh_quantization normalised signed SHORT positions and normals,
    /// unsigned SHORT indices); other combinations are rejected clearly.
    /// </summary>
    public static class ArGlbAccessorDecoder
    {
        public const int Byte = 5120, UnsignedByte = 5121, Short = 5122, UnsignedShort = 5123, UnsignedInt = 5125, Float = 5126;

        public static int ComponentCount(string type)
        {
            switch (type)
            {
                case "SCALAR": return 1;
                case "VEC2": return 2;
                case "VEC3": return 3;
                case "VEC4": return 4;
                default: throw new ArGlbException("unsupported accessor type '" + type + "'");
            }
        }

        public static int ComponentSize(int componentType)
        {
            switch (componentType)
            {
                case Byte: case UnsignedByte: return 1;
                case Short: case UnsignedShort: return 2;
                case UnsignedInt: case Float: return 4;
                default: throw new ArGlbException("unsupported component type " + componentType);
            }
        }

        /// <summary>Decodes a normalised integer value to float. Signed normalised values clamp at -1 (glTF rule).</summary>
        public static float DecodeNormalised(int componentType, long raw)
        {
            switch (componentType)
            {
                case Byte: return Math.Max((float)raw / 127f, -1f);
                case UnsignedByte: return (float)raw / 255f;
                case Short: return Math.Max((float)raw / 32767f, -1f);
                case UnsignedShort: return (float)raw / 65535f;
                default: throw new ArGlbException("component type " + componentType + " cannot be normalised");
            }
        }

        /// <summary>Returns count x components floats (row-major). Integer types are converted; normalised flags are honoured.</summary>
        public static float[] ReadFloats(ArGlbDocument doc, int accessorIndex, out int components)
        {
            var a = Accessor(doc, accessorIndex);
            components = ComponentCount(a.Type);
            if (a.ComponentType == UnsignedInt && a.Normalized) throw new ArGlbException("normalised UNSIGNED_INT is not supported");
            var result = new float[a.Count * components];
            int size = ComponentSize(a.ComponentType);
            int stride, baseOffset;
            Layout(doc, a, components * size, out stride, out baseOffset);
            for (int e = 0; e < a.Count; e++)
            {
                int o = baseOffset + e * stride;
                for (int c = 0; c < components; c++)
                {
                    int at = o + c * size;
                    float v;
                    switch (a.ComponentType)
                    {
                        case Float: v = BitConverter.ToSingle(doc.Bin, at); break;
                        case Short: { short r = BitConverter.ToInt16(doc.Bin, at); v = a.Normalized ? DecodeNormalised(Short, r) : r; break; }
                        case UnsignedShort: { ushort r = BitConverter.ToUInt16(doc.Bin, at); v = a.Normalized ? DecodeNormalised(UnsignedShort, r) : r; break; }
                        case Byte: { sbyte r = (sbyte)doc.Bin[at]; v = a.Normalized ? DecodeNormalised(Byte, r) : r; break; }
                        case UnsignedByte: { byte r = doc.Bin[at]; v = a.Normalized ? DecodeNormalised(UnsignedByte, r) : r; break; }
                        case UnsignedInt: v = BitConverter.ToUInt32(doc.Bin, at); break;
                        default: throw new ArGlbException("unsupported component type " + a.ComponentType);
                    }
                    result[e * components + c] = v;
                }
            }
            return result;
        }

        /// <summary>Reads a SCALAR index accessor (unsigned BYTE, SHORT or INT).</summary>
        public static int[] ReadIndices(ArGlbDocument doc, int accessorIndex)
        {
            var a = Accessor(doc, accessorIndex);
            if (a.Type != "SCALAR") throw new ArGlbException("index accessor must be SCALAR");
            if (a.ComponentType != UnsignedByte && a.ComponentType != UnsignedShort && a.ComponentType != UnsignedInt)
                throw new ArGlbException("index component type " + a.ComponentType + " is not supported");
            int size = ComponentSize(a.ComponentType);
            int stride, baseOffset;
            Layout(doc, a, size, out stride, out baseOffset);
            var r = new int[a.Count];
            for (int i = 0; i < a.Count; i++)
            {
                int at = baseOffset + i * stride;
                switch (a.ComponentType)
                {
                    case UnsignedByte: r[i] = doc.Bin[at]; break;
                    case UnsignedShort: r[i] = BitConverter.ToUInt16(doc.Bin, at); break;
                    default: r[i] = (int)BitConverter.ToUInt32(doc.Bin, at); break;
                }
            }
            return r;
        }

        static ArGlbDocument.Accessor Accessor(ArGlbDocument doc, int index)
        {
            if (index < 0 || index >= doc.Accessors.Count) throw new ArGlbException("accessor index " + index + " is out of range");
            var a = doc.Accessors[index];
            if (a.Sparse) throw new ArGlbException("sparse accessors are not supported");
            if (a.BufferView < 0) throw new ArGlbException("accessor without a buffer view is not supported");
            return a;
        }

        static void Layout(ArGlbDocument doc, ArGlbDocument.Accessor a, int elementSize, out int stride, out int baseOffset)
        {
            if (a.BufferView >= doc.BufferViews.Count) throw new ArGlbException("buffer view index out of range");
            var bv = doc.BufferViews[a.BufferView];
            if (bv.Buffer != 0) throw new ArGlbException("only the embedded BIN buffer (buffer 0) is supported");
            stride = bv.ByteStride > 0 ? bv.ByteStride : elementSize;
            baseOffset = bv.ByteOffset + a.ByteOffset;
            long last = (long)baseOffset + (long)(a.Count - 1) * stride + elementSize;
            if (a.Count > 0 && (baseOffset < 0 || last > doc.Bin.Length))
                throw new ArGlbException("accessor data runs past the end of the BIN chunk");
            if (a.Count > 0 && last > (long)bv.ByteOffset + bv.ByteLength)
                throw new ArGlbException("accessor data runs past the end of its buffer view");
        }
    }
}
