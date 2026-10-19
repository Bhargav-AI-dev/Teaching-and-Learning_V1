using System;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Reads accessor data honouring buffer-view offset, accessor offset, byte stride, component type and normalisation.</summary>
    public static class EomGlbAccessorReader
    {
        public static int ComponentCount(string type)
        {
            switch (type)
            {
                case "SCALAR": return 1;
                case "VEC2": return 2;
                case "VEC3": return 3;
                case "VEC4": return 4;
                case "MAT4": return 16;
                default: throw new EomGlbFormatException("unsupported accessor type '" + type + "'");
            }
        }

        public static int ComponentSize(int componentType)
        {
            switch (componentType)
            {
                case 5120: case 5121: return 1;
                case 5122: case 5123: return 2;
                case 5125: case 5126: return 4;
                default: throw new EomGlbFormatException("unsupported component type " + componentType);
            }
        }

        /// <summary>All components as doubles (count * n). Integer data is converted, normalised data is scaled to [-1,1] / [0,1].</summary>
        public static double[] ReadRaw(EomGlbDocument doc, int accessorIndex, out int components)
        {
            if (accessorIndex < 0 || accessorIndex >= doc.Accessors.Count) throw new EomGlbFormatException("accessor " + accessorIndex + " out of range");
            var a = doc.Accessors[accessorIndex];
            if (a.Sparse) throw new EomGlbFormatException("sparse accessors are not supported");
            components = ComponentCount(a.Type);
            var result = new double[a.Count * components];
            if (a.BufferView < 0) return result; // all zeros per spec
            var bv = doc.BufferViews[a.BufferView];
            int size = ComponentSize(a.ComponentType);
            int elem = size * components;
            int stride = bv.ByteStride > 0 ? bv.ByteStride : elem;
            if (stride < elem) throw new EomGlbFormatException("byte stride " + stride + " is smaller than the element size " + elem);
            int start = bv.ByteOffset + a.ByteOffset;
            if (a.Count > 0)
            {
                long last = (long)start + (long)stride * (a.Count - 1) + elem;
                if (last > bv.ByteOffset + bv.ByteLength || doc.Bin == null || last > doc.Bin.Length) throw new EomGlbFormatException("accessor " + accessorIndex + " runs past its buffer view");
            }
            var bin = doc.Bin;
            for (int e = 0; e < a.Count; e++)
            {
                int o = start + e * stride;
                for (int c = 0; c < components; c++)
                {
                    int p = o + c * size;
                    double v;
                    switch (a.ComponentType)
                    {
                        case 5126: v = BitConverter.ToSingle(bin, p); break;
                        case 5125: v = BitConverter.ToUInt32(bin, p); break;
                        case 5123: v = BitConverter.ToUInt16(bin, p); if (a.Normalized) v /= 65535.0; break;
                        case 5122: v = BitConverter.ToInt16(bin, p); if (a.Normalized) v = Math.Max(v / 32767.0, -1.0); break;
                        case 5121: v = bin[p]; if (a.Normalized) v /= 255.0; break;
                        case 5120: v = (sbyte)bin[p]; if (a.Normalized) v = Math.Max(v / 127.0, -1.0); break;
                        default: throw new EomGlbFormatException("unsupported component type " + a.ComponentType);
                    }
                    result[e * components + c] = v;
                }
            }
            return result;
        }

        static double[] Expect(EomGlbDocument doc, int idx, int n)
        {
            int c; var raw = ReadRaw(doc, idx, out c);
            if (c != n) throw new EomGlbFormatException("accessor " + idx + " has " + c + " components, expected " + n);
            return raw;
        }

        public static Vector2[] ReadVec2(EomGlbDocument doc, int idx)
        {
            var r = Expect(doc, idx, 2); var o = new Vector2[r.Length / 2];
            for (int i = 0; i < o.Length; i++) o[i] = new Vector2((float)r[i * 2], (float)r[i * 2 + 1]);
            return o;
        }

        public static Vector3[] ReadVec3(EomGlbDocument doc, int idx)
        {
            var r = Expect(doc, idx, 3); var o = new Vector3[r.Length / 3];
            for (int i = 0; i < o.Length; i++) o[i] = new Vector3((float)r[i * 3], (float)r[i * 3 + 1], (float)r[i * 3 + 2]);
            return o;
        }

        public static Vector4[] ReadVec4(EomGlbDocument doc, int idx)
        {
            var r = Expect(doc, idx, 4); var o = new Vector4[r.Length / 4];
            for (int i = 0; i < o.Length; i++) o[i] = new Vector4((float)r[i * 4], (float)r[i * 4 + 1], (float)r[i * 4 + 2], (float)r[i * 4 + 3]);
            return o;
        }

        /// <summary>Index data (unsigned byte/short/int). 32-bit indices are supported; values must fit an int.</summary>
        public static int[] ReadIndices(EomGlbDocument doc, int idx)
        {
            var a = doc.Accessors[idx];
            if (a.ComponentType != 5121 && a.ComponentType != 5123 && a.ComponentType != 5125) throw new EomGlbFormatException("index accessor must be unsigned integer");
            var r = Expect(doc, idx, 1); var o = new int[r.Length];
            for (int i = 0; i < o.Length; i++) { if (r[i] > int.MaxValue) throw new EomGlbFormatException("index too large"); o[i] = (int)r[i]; }
            return o;
        }
    }
}