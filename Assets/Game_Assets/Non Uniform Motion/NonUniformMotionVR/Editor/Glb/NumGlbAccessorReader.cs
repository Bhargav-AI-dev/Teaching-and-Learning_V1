using System;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Reads accessors with accessor/buffer-view offsets and byte strides. Supports float, normalized
    /// unsigned byte/short, and unsigned byte/short/int indices.</summary>
    public static class NumGlbAccessorReader
    {
        public const int Byte = 5120, UnsignedByte = 5121, Short = 5122, UnsignedShort = 5123, UnsignedInt = 5125, Float = 5126;

        public static int Components(string type)
        {
            switch (type)
            {
                case "SCALAR": return 1;
                case "VEC2": return 2;
                case "VEC3": return 3;
                case "VEC4": return 4;
                case "MAT4": return 16;
                default: throw new NotSupportedException("accessor type " + type);
            }
        }

        public static int ComponentSize(int componentType)
        {
            switch (componentType)
            {
                case Byte: case UnsignedByte: return 1;
                case Short: case UnsignedShort: return 2;
                case UnsignedInt: case Float: return 4;
                default: throw new NotSupportedException("component type " + componentType);
            }
        }

        /// <summary>Reads an accessor as floats (count x components); normalized integers map to [0,1] / [-1,1].</summary>
        public static float[] ReadFloats(NumGlbDocument doc, int accessorIndex, out int count, out int components)
        {
            var acc = NumGlbJson.O(doc.Accessors[accessorIndex]);
            count = NumGlbJson.Int(acc, "count", 0);
            components = Components(NumGlbJson.Str(acc, "type"));
            int ct = NumGlbJson.Int(acc, "componentType", Float);
            bool normalized = NumGlbJson.Get(acc, "normalized") is bool b && b;
            var result = new float[count * components];
            int viewIndex = NumGlbJson.Int(acc, "bufferView", -1);
            if (viewIndex < 0) return result; // all zeros (sparse not used by the permitted files)
            var view = NumGlbBufferReader.GetView(doc, viewIndex);
            int size = ComponentSize(ct);
            int elem = size * components;
            int stride = view.stride > 0 ? view.stride : elem;
            int start = view.offset + NumGlbJson.Int(acc, "byteOffset", 0);
            var bin = doc.Bin;
            if (count > 0 && start + stride * (count - 1) + elem > view.offset + view.length) throw new IndexOutOfRangeException("accessor " + accessorIndex + " overruns its buffer view");
            for (int i = 0; i < count; i++)
            {
                int p = start + i * stride;
                for (int c = 0; c < components; c++)
                {
                    int q = p + c * size;
                    float v;
                    switch (ct)
                    {
                        case Float: v = BitConverter.ToSingle(bin, q); break;
                        case UnsignedByte: v = normalized ? bin[q] / 255f : bin[q]; break;
                        case Byte: v = normalized ? Mathf.Max((sbyte)bin[q] / 127f, -1f) : (sbyte)bin[q]; break;
                        case UnsignedShort: { ushort u = BitConverter.ToUInt16(bin, q); v = normalized ? u / 65535f : u; break; }
                        case Short: { short s = BitConverter.ToInt16(bin, q); v = normalized ? Mathf.Max(s / 32767f, -1f) : s; break; }
                        case UnsignedInt: v = BitConverter.ToUInt32(bin, q); break;
                        default: throw new NotSupportedException("component type " + ct);
                    }
                    result[i * components + c] = v;
                }
            }
            return result;
        }

        /// <summary>Reads an index accessor (unsigned byte, short or 32-bit int) without precision loss.</summary>
        public static int[] ReadIndices(NumGlbDocument doc, int accessorIndex)
        {
            var acc = NumGlbJson.O(doc.Accessors[accessorIndex]);
            int count = NumGlbJson.Int(acc, "count", 0);
            int ct = NumGlbJson.Int(acc, "componentType", UnsignedInt);
            var view = NumGlbBufferReader.GetView(doc, NumGlbJson.Int(acc, "bufferView", 0));
            int size = ComponentSize(ct);
            int stride = view.stride > 0 ? view.stride : size;
            int start = view.offset + NumGlbJson.Int(acc, "byteOffset", 0);
            var r = new int[count];
            var bin = doc.Bin;
            for (int i = 0; i < count; i++)
            {
                int p = start + i * stride;
                switch (ct)
                {
                    case UnsignedByte: r[i] = bin[p]; break;
                    case UnsignedShort: r[i] = BitConverter.ToUInt16(bin, p); break;
                    case UnsignedInt:
                        uint u = BitConverter.ToUInt32(bin, p);
                        if (u > int.MaxValue) throw new OverflowException("index too large");
                        r[i] = (int)u; break;
                    default: throw new NotSupportedException("index component type " + ct);
                }
            }
            return r;
        }
    }
}