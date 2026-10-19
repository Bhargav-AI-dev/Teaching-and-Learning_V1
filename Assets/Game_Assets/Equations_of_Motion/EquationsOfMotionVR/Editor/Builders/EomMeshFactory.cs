using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Procedural meshes for generated interaction shapes and background silhouettes (no external art).</summary>
    public static class EomMeshFactory
    {
        sealed class B
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> t = new List<int>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float uScale = 1f, float vScale = 1f)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (int k = 0; k < 4; k++) n.Add(normal);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, vScale)); uv.Add(new Vector2(uScale, vScale)); uv.Add(new Vector2(uScale, 0));
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3? want = null)
            {
                var nn = Vector3.Cross(b - a, c - a).normalized;
                if (want.HasValue && Vector3.Dot(nn, want.Value) < 0f) { var s = b; b = c; c = s; nn = -nn; }
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); n.Add(nn); n.Add(nn); n.Add(nn);
                uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one);
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }
            /// <summary>Makes every triangle's winding agree with its authored normal (Unity front faces are clockwise).</summary>
            public void FixWinding()
            {
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    var g = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                    var want = n[t[i]] + n[t[i + 1]] + n[t[i + 2]];
                    if (Vector3.Dot(g, want) < 0f) { int s = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = s; }
                }
            }
            public Mesh Build(string name)
            {
                FixWinding();
                var m = new Mesh { name = name };
                if (v.Count > 65535) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
                m.RecalculateBounds(); m.RecalculateTangents();
                return m;
            }
        }

        /// <summary>Axis-aligned box centred on the origin. UVs tile per metre when uvPerMetre is set.</summary>
        public static Mesh Box(string name, Vector3 size, float uvPerMetre = 0f)
        {
            var b = new B();
            Vector3 h = size * 0.5f;
            float ux = uvPerMetre > 0 ? size.x * uvPerMetre : 1f, uy = uvPerMetre > 0 ? size.y * uvPerMetre : 1f, uz = uvPerMetre > 0 ? size.z * uvPerMetre : 1f;
            // -Z (front)
            b.Quad(new Vector3(-h.x, -h.y, -h.z), new Vector3(-h.x, h.y, -h.z), new Vector3(h.x, h.y, -h.z), new Vector3(h.x, -h.y, -h.z), Vector3.back, ux, uy);
            // +Z
            b.Quad(new Vector3(h.x, -h.y, h.z), new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z), new Vector3(-h.x, -h.y, h.z), Vector3.forward, ux, uy);
            // -X
            b.Quad(new Vector3(-h.x, -h.y, h.z), new Vector3(-h.x, h.y, h.z), new Vector3(-h.x, h.y, -h.z), new Vector3(-h.x, -h.y, -h.z), Vector3.left, uz, uy);
            // +X
            b.Quad(new Vector3(h.x, -h.y, -h.z), new Vector3(h.x, h.y, -h.z), new Vector3(h.x, h.y, h.z), new Vector3(h.x, -h.y, h.z), Vector3.right, uz, uy);
            // +Y
            b.Quad(new Vector3(-h.x, h.y, -h.z), new Vector3(-h.x, h.y, h.z), new Vector3(h.x, h.y, h.z), new Vector3(h.x, h.y, -h.z), Vector3.up, ux, uz);
            // -Y
            b.Quad(new Vector3(-h.x, -h.y, h.z), new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z), new Vector3(h.x, -h.y, h.z), Vector3.down, ux, uz);
            return b.Build(name);
        }

        /// <summary>Box with chamfered edges (8 corner-cut faces approximated by an inset top/bottom ring).</summary>
        public static Mesh Chamfered(string name, Vector3 size, float c)
        {
            var b = new B();
            Vector3 h = size * 0.5f;
            c = Mathf.Min(c, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
            // front face inset, back face inset, and 4 sloped side bands per face (front/back)
            Vector3 fo0 = new Vector3(-h.x, -h.y, -h.z + c), fo1 = new Vector3(-h.x, h.y, -h.z + c), fo2 = new Vector3(h.x, h.y, -h.z + c), fo3 = new Vector3(h.x, -h.y, -h.z + c);
            Vector3 fi0 = new Vector3(-h.x + c, -h.y + c, -h.z), fi1 = new Vector3(-h.x + c, h.y - c, -h.z), fi2 = new Vector3(h.x - c, h.y - c, -h.z), fi3 = new Vector3(h.x - c, -h.y + c, -h.z);
            b.Quad(fi0, fi1, fi2, fi3, Vector3.back);
            b.Quad(fo0, fo1, fi1, fi0, (Vector3.left + Vector3.back).normalized);
            b.Quad(fo1, fo2, fi2, fi1, (Vector3.up + Vector3.back).normalized);
            b.Quad(fo2, fo3, fi3, fi2, (Vector3.right + Vector3.back).normalized);
            b.Quad(fo3, fo0, fi0, fi3, (Vector3.down + Vector3.back).normalized);
            Vector3 bo0 = new Vector3(h.x, -h.y, h.z - c), bo1 = new Vector3(h.x, h.y, h.z - c), bo2 = new Vector3(-h.x, h.y, h.z - c), bo3 = new Vector3(-h.x, -h.y, h.z - c);
            Vector3 bi0 = new Vector3(h.x - c, -h.y + c, h.z), bi1 = new Vector3(h.x - c, h.y - c, h.z), bi2 = new Vector3(-h.x + c, h.y - c, h.z), bi3 = new Vector3(-h.x + c, -h.y + c, h.z);
            b.Quad(bi0, bi1, bi2, bi3, Vector3.forward);
            b.Quad(bo0, bo1, bi1, bi0, (Vector3.right + Vector3.forward).normalized);
            b.Quad(bo1, bo2, bi2, bi1, (Vector3.up + Vector3.forward).normalized);
            b.Quad(bo2, bo3, bi3, bi2, (Vector3.left + Vector3.forward).normalized);
            b.Quad(bo3, bo0, bi0, bi3, (Vector3.down + Vector3.forward).normalized);
            // sides between front ring and back ring
            b.Quad(new Vector3(-h.x, -h.y, h.z - c), new Vector3(-h.x, h.y, h.z - c), fo1, fo0, Vector3.left);
            b.Quad(fo1, new Vector3(-h.x, h.y, h.z - c), new Vector3(h.x, h.y, h.z - c), fo2, Vector3.up);
            b.Quad(fo3, fo2, new Vector3(h.x, h.y, h.z - c), new Vector3(h.x, -h.y, h.z - c), Vector3.right);
            b.Quad(new Vector3(-h.x, -h.y, h.z - c), fo0, fo3, new Vector3(h.x, -h.y, h.z - c), Vector3.down);
            return b.Build(name);
        }

        public static Mesh Quad(string name, float w, float h)
        {
            var b = new B();
            b.Quad(new Vector3(-w / 2, -h / 2, 0), new Vector3(-w / 2, h / 2, 0), new Vector3(w / 2, h / 2, 0), new Vector3(w / 2, -h / 2, 0), Vector3.back);
            return b.Build(name);
        }

        /// <summary>Cylinder along +Y (or a disc facing -Z when faceZ is true), centred on the origin.</summary>
        public static Mesh Cylinder(string name, float radius, float height, int seg, bool faceZ = false)
        {
            var b = new B();
            float h = height / 2;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, 0, Mathf.Sin(a0) * radius), p1 = new Vector3(Mathf.Cos(a1) * radius, 0, Mathf.Sin(a1) * radius);
                var nn = ((p0 + p1) * 0.5f).normalized;
                b.Quad(p1 + Vector3.down * h, p1 + Vector3.up * h, p0 + Vector3.up * h, p0 + Vector3.down * h, nn);
                b.Tri(Vector3.up * h, p0 + Vector3.up * h, p1 + Vector3.up * h, Vector3.up);
                b.Tri(Vector3.down * h, p1 + Vector3.down * h, p0 + Vector3.down * h, Vector3.down);
            }
            var m = b.Build(name);
            if (faceZ)
            {
                var v = m.vertices; var n = m.normals;
                var r = Quaternion.Euler(-90f, 0f, 0f);
                for (int i = 0; i < v.Length; i++) { v[i] = r * v[i]; n[i] = r * n[i]; }
                m.vertices = v; m.normals = n; m.RecalculateBounds(); m.RecalculateTangents();
            }
            return m;
        }

        /// <summary>Flat ring (annulus) in the XY plane facing -Z.</summary>
        public static Mesh Ring(string name, float inner, float outer, int seg)
        {
            var b = new B();
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                Vector3 i0 = new Vector3(Mathf.Cos(a0) * inner, Mathf.Sin(a0) * inner), i1 = new Vector3(Mathf.Cos(a1) * inner, Mathf.Sin(a1) * inner);
                Vector3 o0 = new Vector3(Mathf.Cos(a0) * outer, Mathf.Sin(a0) * outer), o1 = new Vector3(Mathf.Cos(a1) * outer, Mathf.Sin(a1) * outer);
                b.Quad(i0, o0, o1, i1, Vector3.back);
            }
            return b.Build(name);
        }

        /// <summary>Rectangular outline (four bars) in the XY plane, facing -Z.</summary>
        public static Mesh Outline(string name, float w, float h, float bar, float depth)
        {
            var parts = new List<CombineInstance>();
            var hb = Box(name + "_h", new Vector3(w, bar, depth));
            var vb = Box(name + "_v", new Vector3(bar, h, depth));
            parts.Add(new CombineInstance { mesh = hb, transform = Matrix4x4.Translate(new Vector3(0, h / 2 - bar / 2, 0)) });
            parts.Add(new CombineInstance { mesh = hb, transform = Matrix4x4.Translate(new Vector3(0, -h / 2 + bar / 2, 0)) });
            parts.Add(new CombineInstance { mesh = vb, transform = Matrix4x4.Translate(new Vector3(-w / 2 + bar / 2, 0, 0)) });
            parts.Add(new CombineInstance { mesh = vb, transform = Matrix4x4.Translate(new Vector3(w / 2 - bar / 2, 0, 0)) });
            var m = new Mesh { name = name };
            m.CombineMeshes(parts.ToArray(), true, true);
            Object.DestroyImmediate(hb); Object.DestroyImmediate(vb);
            return m;
        }

        /// <summary>Dashed outline: short bars along each edge (the reference's dashed slot outline).</summary>
        public static Mesh DashedOutline(string name, float w, float h, float bar, float dash, float gap, float depth)
        {
            var parts = new List<CombineInstance>();
            var temp = new List<Mesh>();
            System.Action<Vector3, Vector3> edge = (a, c) =>
            {
                float len = Vector3.Distance(a, c);
                var dir = (c - a).normalized;
                for (float s = 0; s < len - 0.001f; s += dash + gap)
                {
                    float l = Mathf.Min(dash, len - s);
                    bool horiz = Mathf.Abs(dir.x) > 0.5f;
                    var mesh = Box(name + "_d", horiz ? new Vector3(l, bar, depth) : new Vector3(bar, l, depth));
                    temp.Add(mesh);
                    parts.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.Translate(a + dir * (s + l / 2)) });
                }
            };
            edge(new Vector3(-w / 2, h / 2 - bar / 2), new Vector3(w / 2, h / 2 - bar / 2));
            edge(new Vector3(-w / 2, -h / 2 + bar / 2), new Vector3(w / 2, -h / 2 + bar / 2));
            edge(new Vector3(-w / 2 + bar / 2, -h / 2), new Vector3(-w / 2 + bar / 2, h / 2));
            edge(new Vector3(w / 2 - bar / 2, -h / 2), new Vector3(w / 2 - bar / 2, h / 2));
            var m = new Mesh { name = name };
            m.CombineMeshes(parts.ToArray(), true, true);
            foreach (var t in temp) Object.DestroyImmediate(t);
            return m;
        }

        public static Mesh Cone(string name, float radius, float height, int seg)
        {
            var b = new B();
            var tip = Vector3.up * height;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, 0, Mathf.Sin(a0) * radius), p1 = new Vector3(Mathf.Cos(a1) * radius, 0, Mathf.Sin(a1) * radius);
                b.Tri(p1, tip, p0, ((p0 + p1) * 0.5f).normalized + Vector3.up * 0.3f);
                b.Tri(Vector3.zero, p0, p1, Vector3.down);
            }
            return b.Build(name);
        }

        /// <summary>A stepped mesa silhouette: stacked, slightly shrinking irregular prisms with flat tops (low-poly canyon rock).</summary>
        public static Mesh Mesa(string name, int seed, float radius, float height, int tiers)
        {
            var rng = new System.Random(seed);
            var b = new B();
            float baseY = 0f;
            for (int k = 0; k < tiers; k++)
            {
                int seg = 7 + rng.Next(4);
                float r = radius * (1f - 0.2f * k) * (0.9f + 0.2f * (float)rng.NextDouble());
                float th = height / tiers * (0.8f + 0.4f * (float)rng.NextDouble());
                var ring = new Vector3[seg];
                for (int i = 0; i < seg; i++)
                {
                    float a = i * Mathf.PI * 2 / seg + (float)rng.NextDouble() * 0.3f;
                    float rr = r * (0.75f + 0.35f * (float)rng.NextDouble());
                    ring[i] = new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr * 0.8f);
                }
                for (int i = 0; i < seg; i++)
                {
                    var p0 = ring[i] + Vector3.up * baseY; var p1 = ring[(i + 1) % seg] + Vector3.up * baseY;
                    var q0 = ring[i] * 0.96f + Vector3.up * (baseY + th); var q1 = ring[(i + 1) % seg] * 0.96f + Vector3.up * (baseY + th);
                    var nn = Vector3.Cross(q0 - p0, p1 - p0).normalized;
                    b.Quad(p0, q0, q1, p1, -nn);
                    b.Tri(Vector3.up * (baseY + th), q1, q0, Vector3.up);
                }
                baseY += th;
            }
            return b.Build(name);
        }

        /// <summary>A white glove: palm block plus four fingers and a thumb (procedural, low poly).</summary>
        public static Mesh Glove(string name, bool left)
        {
            var parts = new List<CombineInstance>();
            var temp = new List<Mesh>();
            float s = left ? -1f : 1f;
            System.Action<Vector3, Vector3, Quaternion> add = (size, pos, rot) =>
            {
                var m = Chamfered(name + "_p", size, Mathf.Min(size.x, size.y) * 0.35f);
                temp.Add(m);
                parts.Add(new CombineInstance { mesh = m, transform = Matrix4x4.TRS(pos, rot, Vector3.one) });
            };
            add(new Vector3(0.085f, 0.03f, 0.1f), new Vector3(0, 0, 0), Quaternion.identity);                        // palm
            for (int i = 0; i < 4; i++) add(new Vector3(0.019f, 0.022f, 0.075f), new Vector3((-0.03f + i * 0.02f) * s, 0.002f, 0.085f), Quaternion.Euler(12f, 0, 0));
            add(new Vector3(0.022f, 0.022f, 0.06f), new Vector3(-0.052f * s, -0.004f, 0.02f), Quaternion.Euler(0, -40f * s, 0));
            add(new Vector3(0.09f, 0.045f, 0.06f), new Vector3(0, -0.005f, -0.075f), Quaternion.identity);              // cuff
            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            foreach (var t in temp) Object.DestroyImmediate(t);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}