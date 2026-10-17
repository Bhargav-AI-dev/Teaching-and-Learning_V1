using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>Flat-shaded low-poly mesh builder with multiple submeshes (one per material slot).</summary>
    public sealed class VelocityMeshBuilder
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<List<int>> submeshes = new List<List<int>>();

        List<int> Sub(int index)
        {
            while (submeshes.Count <= index) submeshes.Add(new List<int>());
            return submeshes[index];
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, int submesh = 0)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n.Normalize();
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            uvs.Add(new Vector2(a.x + a.z, a.y)); uvs.Add(new Vector2(b.x + b.z, b.y)); uvs.Add(new Vector2(c.x + c.z, c.y));
            var s = Sub(submesh);
            s.Add(i); s.Add(i + 1); s.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int submesh = 0)
        {
            Triangle(a, b, c, submesh);
            Triangle(a, c, d, submesh);
        }

        /// <summary>Axis-aligned box (outward faces) centred at c with size s, optionally rotated.</summary>
        public void Box(Vector3 c, Vector3 s, Quaternion r, int submesh = 0)
        {
            Vector3 h = s * 0.5f;
            Vector3 P(float x, float y, float z) => c + r * new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), submesh);
            Quad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), submesh);
            Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), submesh);
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), submesh);
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), submesh);
            Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), submesh);
        }

        /// <summary>Faceted cone/frustum (n sides) from radius r0 at y0 to r1 at y1 around centre c.</summary>
        public void Frustum(Vector3 c, float r0, float r1, float y0, float y1, int sides, float twist, int submesh = 0, bool capBottom = false)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = twist + i * Mathf.PI * 2f / sides, a1 = twist + (i + 1) * Mathf.PI * 2f / sides;
                Vector3 b0 = c + new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
                Vector3 b1 = c + new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
                Vector3 t0 = c + new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
                Vector3 t1 = c + new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
                if (r1 <= 1e-5f) Triangle(b0, t0, b1, submesh);
                else Quad(b0, t0, t1, b1, submesh);
                if (capBottom) Triangle(c + Vector3.up * y0, b0, b1, submesh);
                if (r1 > 1e-5f) Triangle(c + Vector3.up * y1, t1, t0, submesh);
            }
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            Fill(mesh);
            return mesh;
        }

        public void Fill(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = Mathf.Max(1, submeshes.Count);
            for (int i = 0; i < submeshes.Count; i++) mesh.SetTriangles(submeshes[i], i, true);
            mesh.RecalculateBounds();
        }
    }
}