using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Converts glTF primitives to Unity meshes. glTF is right-handed (+Y up, +Z forward); Unity is left-handed, so X
    /// is mirrored: positions/normals (-x, y, z), tangents (-x, y, z, -w), rotations (x, -y, -z, w), matrices S M S,
    /// and every triangle's winding is reversed. UV v is flipped (1 - v).
    /// </summary>
    public static class NumGlbMeshFactory
    {
        public static Vector3 ConvertVector(float x, float y, float z) { return new Vector3(-x, y, z); }
        public static Vector4 ConvertTangent(float x, float y, float z, float w) { return new Vector4(-x, y, z, -w); }
        public static Quaternion ConvertRotation(float x, float y, float z, float w) { return new Quaternion(x, -y, -z, w); }

        /// <summary>glTF column-major 4x4 -> Unity matrix in Unity's handedness.</summary>
        public static Matrix4x4 ConvertMatrix(float[] m)
        {
            var g = new Matrix4x4();
            for (int c = 0; c < 4; c++) for (int r = 0; r < 4; r++) g[r, c] = m[c * 4 + r];
            var s = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));
            return s * g * s;
        }

        public static void Decompose(Matrix4x4 m, out Vector3 t, out Quaternion r, out Vector3 s)
        {
            t = m.GetColumn(3);
            Vector3 c0 = m.GetColumn(0), c1 = m.GetColumn(1), c2 = m.GetColumn(2);
            s = new Vector3(c0.magnitude, c1.magnitude, c2.magnitude);
            if (Vector3.Dot(Vector3.Cross(c0, c1), c2) < 0f) { s.x = -s.x; c0 = -c0; }
            r = c2.sqrMagnitude > 1e-12f && c1.sqrMagnitude > 1e-12f ? Quaternion.LookRotation(c2 / s.z, c1 / s.y) : Quaternion.identity;
        }

        /// <summary>Reverses triangle winding in place (a, b, c) -> (a, c, b).</summary>
        public static void FlipWinding(int[] indices)
        {
            for (int i = 0; i + 2 < indices.Length; i += 3) { int t = indices[i + 1]; indices[i + 1] = indices[i + 2]; indices[i + 2] = t; }
        }

        public sealed class Stats { public int primitives, triangles, vertices, uint32Meshes, rebuiltNormals; }

        public static Mesh BuildPrimitive(NumGlbDocument doc, Dictionary<string, object> primitive, string name, Stats stats)
        {
            int mode = NumGlbJson.Int(primitive, "mode", 4);
            if (mode != 4) { Debug.LogWarning($"[NUM GLB] {name}: primitive mode {mode} skipped (only TRIANGLES)"); return null; }
            var attrs = NumGlbJson.O(NumGlbJson.Get(primitive, "attributes"));
            int posAcc = NumGlbJson.Int(attrs, "POSITION", -1);
            if (posAcc < 0) return null;
            var p = NumGlbAccessorReader.ReadFloats(doc, posAcc, out int count, out _);
            var verts = new Vector3[count];
            for (int i = 0; i < count; i++) verts[i] = ConvertVector(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]);
            var mesh = new Mesh { name = name };
            if (count > 65535) { mesh.indexFormat = IndexFormat.UInt32; stats.uint32Meshes++; }
            mesh.vertices = verts;

            int nAcc = NumGlbJson.Int(attrs, "NORMAL", -1);
            if (nAcc >= 0)
            {
                var n = NumGlbAccessorReader.ReadFloats(doc, nAcc, out _, out _);
                var normals = new Vector3[count];
                for (int i = 0; i < count; i++) normals[i] = ConvertVector(n[i * 3], n[i * 3 + 1], n[i * 3 + 2]);
                mesh.normals = normals;
            }
            int tAcc = NumGlbJson.Int(attrs, "TANGENT", -1);
            if (tAcc >= 0)
            {
                var t = NumGlbAccessorReader.ReadFloats(doc, tAcc, out _, out _);
                var tangents = new Vector4[count];
                for (int i = 0; i < count; i++) tangents[i] = ConvertTangent(t[i * 4], t[i * 4 + 1], t[i * 4 + 2], t[i * 4 + 3]);
                mesh.tangents = tangents;
            }
            int uvAcc = NumGlbJson.Int(attrs, "TEXCOORD_0", -1);
            if (uvAcc >= 0)
            {
                var uv = NumGlbAccessorReader.ReadFloats(doc, uvAcc, out _, out _);
                var uvs = new Vector2[count];
                for (int i = 0; i < count; i++) uvs[i] = new Vector2(uv[i * 2], 1f - uv[i * 2 + 1]);
                mesh.uv = uvs;
            }
            int cAcc = NumGlbJson.Int(attrs, "COLOR_0", -1);
            if (cAcc >= 0)
            {
                var c = NumGlbAccessorReader.ReadFloats(doc, cAcc, out _, out int comps);
                var cols = new Color[count];
                for (int i = 0; i < count; i++) cols[i] = new Color(c[i * comps], c[i * comps + 1], c[i * comps + 2], comps > 3 ? c[i * comps + 3] : 1f);
                mesh.colors = cols;
            }
            int iAcc = NumGlbJson.Int(primitive, "indices", -1);
            int[] idx;
            if (iAcc >= 0) idx = NumGlbAccessorReader.ReadIndices(doc, iAcc);
            else { idx = new int[count]; for (int i = 0; i < count; i++) idx[i] = i; }
            FlipWinding(idx);
            mesh.SetIndices(idx, MeshTopology.Triangles, 0, true);
            if (nAcc < 0) { mesh.RecalculateNormals(); stats.rebuiltNormals++; }
            if (tAcc < 0 && uvAcc >= 0) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            stats.primitives++;
            stats.triangles += idx.Length / 3;
            stats.vertices += count;
            return mesh;
        }
    }
}