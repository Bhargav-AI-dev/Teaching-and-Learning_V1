using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Triangle-soup mesh builder with per-vertex normals and optional sub-meshes. Winding is corrected automatically so
    /// that every triangle faces the normals it was given (Unity front faces are clockwise, normal = cross(b - a, c - a)).
    /// </summary>
    public sealed class ArMeshBuilder
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<List<int>> submeshes = new List<List<int>>();

        public int VertexCount { get { return vertices.Count; } }

        public ArMeshBuilder()
        {
            submeshes.Add(new List<int>());
        }

        List<int> Sub(int index)
        {
            while (submeshes.Count <= index) submeshes.Add(new List<int>());
            return submeshes[index];
        }

        /// <summary>Adds a triangle. The winding is flipped when it disagrees with the average of the supplied normals.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, int submesh = 0)
        {
            Vector3 face = Vector3.Cross(b - a, c - a);
            if (face.sqrMagnitude < 1e-14f) return;
            Vector3 want = na + nb + nc;
            bool flip = Vector3.Dot(face, want) < 0f;
            int i = vertices.Count;
            if (!flip)
            {
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                normals.Add(na); normals.Add(nb); normals.Add(nc);
            }
            else
            {
                vertices.Add(a); vertices.Add(c); vertices.Add(b);
                normals.Add(na); normals.Add(nc); normals.Add(nb);
            }
            uvs.Add(Vector2.zero); uvs.Add(Vector2.zero); uvs.Add(Vector2.zero);
            var s = Sub(submesh);
            s.Add(i); s.Add(i + 1); s.Add(i + 2);
        }

        /// <summary>Flat-shaded triangle: the normal comes from the geometry, oriented along <paramref name="hint"/>.</summary>
        public void FlatTri(Vector3 a, Vector3 b, Vector3 c, Vector3 hint, int submesh = 0)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-14f) return;
            n.Normalize();
            if (Vector3.Dot(n, hint) < 0f) n = -n;
            Tri(a, b, c, n, n, n, submesh);
        }

        /// <summary>Flat quad (two triangles) facing <paramref name="normal"/>.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, int submesh = 0)
        {
            Tri(a, b, c, normal, normal, normal, submesh);
            Tri(a, c, d, normal, normal, normal, submesh);
        }

        /// <summary>Quad with its own normal per corner (smooth shading along a lathe).</summary>
        public void SmoothQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, int submesh = 0)
        {
            Tri(a, b, c, na, nb, nc, submesh);
            Tri(a, c, d, na, nc, nd, submesh);
        }

        /// <summary>Appends another mesh transformed by a matrix, into the given sub-mesh.</summary>
        public void Append(Mesh mesh, Matrix4x4 m, int submesh = 0, int sourceSubmesh = -1)
        {
            var v = mesh.vertices;
            var n = mesh.normals;
            int baseIndex = vertices.Count;
            Matrix4x4 nm = m.inverse.transpose;
            for (int i = 0; i < v.Length; i++)
            {
                vertices.Add(m.MultiplyPoint3x4(v[i]));
                normals.Add(n.Length > i ? nm.MultiplyVector(n[i]).normalized : Vector3.up);
                uvs.Add(Vector2.zero);
            }
            bool mirrored = m.determinant < 0f;
            var s = Sub(submesh);
            for (int sm = 0; sm < mesh.subMeshCount; sm++)
            {
                if (sourceSubmesh >= 0 && sm != sourceSubmesh) continue;
                var t = mesh.GetTriangles(sm);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    s.Add(baseIndex + t[i]);
                    s.Add(baseIndex + (mirrored ? t[i + 2] : t[i + 1]));
                    s.Add(baseIndex + (mirrored ? t[i + 1] : t[i + 2]));
                }
            }
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            int count = 0;
            for (int i = 0; i < submeshes.Count; i++) if (submeshes[i].Count > 0 || i == 0) count = i + 1;
            mesh.subMeshCount = Mathf.Max(1, count);
            for (int i = 0; i < mesh.subMeshCount; i++) mesh.SetTriangles(submeshes[i], i);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
