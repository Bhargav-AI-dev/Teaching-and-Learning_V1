using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>
    /// colored_cubes.glb stores ~30 loose cubes in two meshes. This splits them into connected components, un-rotates each
    /// cube from its face normals, normalises it to a unit cube (UVs kept, so the supplied texture still colours it) and
    /// classifies its colour from the texture. One representative mesh per colour is saved.
    /// </summary>
    public static class EomCubeVisualExtractor
    {
        public enum CubeColor { Red, Blue, Green, Yellow, Purple }

        public sealed class Component
        {
            public List<int> Triangles = new List<int>();
            public EomGlbMeshData Source;
            public Bounds Bounds;
            public Vector2 MeanUv;
        }

        sealed class UnionFind
        {
            readonly int[] p;
            public UnionFind(int n) { p = new int[n]; for (int i = 0; i < n; i++) p[i] = i; }
            public int Find(int x) { while (p[x] != x) { p[x] = p[p[x]]; x = p[x]; } return x; }
            public void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) p[a] = b; }
        }

        public static List<Component> Split(EomGlbMeshData d)
        {
            int n = d.Positions.Length;
            var uf = new UnionFind(n);
            var byPos = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < n; i++)
            {
                var q = Vector3Int.RoundToInt(d.Positions[i] * 1000f);
                int other;
                if (byPos.TryGetValue(q, out other)) uf.Union(i, other); else byPos[q] = i;
            }
            for (int t = 0; t < d.Indices.Length; t += 3) { uf.Union(d.Indices[t], d.Indices[t + 1]); uf.Union(d.Indices[t], d.Indices[t + 2]); }
            var map = new Dictionary<int, Component>();
            for (int t = 0; t < d.Indices.Length; t += 3)
            {
                int root = uf.Find(d.Indices[t]);
                Component c;
                if (!map.TryGetValue(root, out c)) { c = new Component { Source = d }; map[root] = c; }
                c.Triangles.Add(d.Indices[t]); c.Triangles.Add(d.Indices[t + 1]); c.Triangles.Add(d.Indices[t + 2]);
            }
            var list = new List<Component>(map.Values);
            foreach (var c in list)
            {
                var b = new Bounds(d.Positions[c.Triangles[0]], Vector3.zero);
                Vector2 uv = Vector2.zero;
                foreach (int v in c.Triangles) { b.Encapsulate(d.Positions[v]); if (d.Uv != null) uv += d.Uv[v]; }
                c.Bounds = b; c.MeanUv = uv / c.Triangles.Count;
            }
            return list;
        }

        public static CubeColor Classify(Color c)
        {
            float h, s, v;
            Color.RGBToHSV(c, out h, out s, out v);
            float deg = h * 360f;
            if (deg < 20f || deg >= 330f) return CubeColor.Red;
            if (deg < 75f) return CubeColor.Yellow;
            if (deg < 170f) return CubeColor.Green;
            if (deg < 255f) return CubeColor.Blue;
            return CubeColor.Purple;
        }

        public static Quaternion Orientation(Component c)
        {
            var d = c.Source;
            Vector3 a1 = Vector3.zero, a2 = Vector3.zero;
            for (int t = 0; t < c.Triangles.Count; t += 3)
            {
                var n = Vector3.Cross(d.Positions[c.Triangles[t + 1]] - d.Positions[c.Triangles[t]], d.Positions[c.Triangles[t + 2]] - d.Positions[c.Triangles[t]]);
                if (n.sqrMagnitude < 1e-10f) continue;
                n.Normalize();
                if (a1 == Vector3.zero) { a1 = n; continue; }
                if (Mathf.Abs(Vector3.Dot(a1, n)) < 0.15f) { a2 = n; break; }
            }
            if (a1 == Vector3.zero || a2 == Vector3.zero) return Quaternion.identity;
            a2 = Vector3.Normalize(a2 - Vector3.Dot(a2, a1) * a1);
            return Quaternion.LookRotation(Vector3.Cross(a1, a2), a2);
        }

        public static Mesh Normalize(Component c, string name)
        {
            var d = c.Source;
            var inv = Quaternion.Inverse(Orientation(c));
            var remap = new Dictionary<int, int>();
            var pos = new List<Vector3>(); var nor = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            Vector3 centre = c.Bounds.center;
            float extent = 0f;
            foreach (int v in c.Triangles) { var l = inv * (d.Positions[v] - centre); extent = Mathf.Max(extent, Mathf.Abs(l.x), Mathf.Abs(l.y), Mathf.Abs(l.z)); }
            if (extent < 1e-6f) extent = 1f;
            float s = 0.5f / extent;
            foreach (int v in c.Triangles)
            {
                int ni;
                if (!remap.TryGetValue(v, out ni))
                {
                    ni = pos.Count; remap[v] = ni;
                    pos.Add(inv * (d.Positions[v] - centre) * s);
                    nor.Add(d.Normals != null ? (inv * d.Normals[v]).normalized : Vector3.up);
                    uv.Add(d.Uv != null ? d.Uv[v] : Vector2.zero);
                }
                tri.Add(ni);
            }
            // re-centre after rotation (the AABB centre of a rotated cube is its centre, but guard against chamfer asymmetry)
            var lb = new Bounds(pos[0], Vector3.zero);
            foreach (var p in pos) lb.Encapsulate(p);
            for (int i = 0; i < pos.Count; i++) pos[i] -= lb.center;
            var m = new Mesh { name = name };
            m.SetVertices(pos); m.SetNormals(nor); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            if (d.Normals == null) m.RecalculateNormals();
            m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Majority colour over the component's triangles (sampled at each triangle's UV centroid).</summary>
        public static CubeColor Vote(Component c, Texture2D tex)
        {
            var votes = new int[5];
            var d = c.Source;
            if (tex == null || d.Uv == null) return CubeColor.Red;
            for (int t = 0; t < c.Triangles.Count; t += 3)
            {
                var uv = (d.Uv[c.Triangles[t]] + d.Uv[c.Triangles[t + 1]] + d.Uv[c.Triangles[t + 2]]) / 3f;
                var col = tex.GetPixelBilinear(uv.x, uv.y);
                float h, s, v;
                Color.RGBToHSV(col, out h, out s, out v);
                if (s < 0.25f || v < 0.15f) continue; // edges / dark seams do not vote
                votes[(int)Classify(col)]++;
            }
            int best = 0;
            for (int i = 1; i < 5; i++) if (votes[i] > votes[best]) best = i;
            return (CubeColor)best;
        }

        public sealed class Extraction
        {
            public Dictionary<CubeColor, Mesh> Meshes = new Dictionary<CubeColor, Mesh>();
            public Dictionary<CubeColor, int> Counts = new Dictionary<CubeColor, int>();
            public int Components;
            public string Notes = string.Empty;
        }

        public static Extraction Extract(List<EomGlbMeshData> data, Texture2D readableBase)
        {
            var ex = new Extraction();
            var best = new Dictionary<CubeColor, Component>();
            foreach (var d in data)
                foreach (var c in Split(d))
                {
                    if (c.Triangles.Count < 36) continue;
                    ex.Components++;
                    var cls = Vote(c, readableBase);
                    int n; ex.Counts.TryGetValue(cls, out n); ex.Counts[cls] = n + 1;
                    Component cur;
                    if (!best.TryGetValue(cls, out cur) || c.Triangles.Count < cur.Triangles.Count) best[cls] = c;
                }
            foreach (var kv in best)
            {
                string name = "Eom_Cube_" + kv.Key;
                ex.Meshes[kv.Key] = EomGlbPrefabBuilder.SaveMesh(Normalize(kv.Value, name), EomEditorPaths.Meshes + "/" + name + ".asset");
            }
            foreach (CubeColor cc in System.Enum.GetValues(typeof(CubeColor)))
                if (!ex.Meshes.ContainsKey(cc)) ex.Notes += "No " + cc + " cube found; that colour falls back to a primitive cube. ";
            return ex;
        }
    }
}