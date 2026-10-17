using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Procedural low-poly meshes (flat shaded) saved as sub-assets of one generated container that is
    /// updated in place on rebuild.</summary>
    public static class NumMeshKit
    {
        public const string ContainerPath = NumEditorPaths.GeneratedMeshes + "/NUM_ProceduralMeshes.asset";
        static Dictionary<string, Mesh> stored;
        static Object container;
        static HashSet<string> touched;

        public static void BeginSession()
        {
            NumEditorPaths.EnsureFolder(NumEditorPaths.GeneratedMeshes);
            stored = new Dictionary<string, Mesh>();
            touched = new HashSet<string>();
            container = AssetDatabase.LoadMainAssetAtPath(ContainerPath);
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ContainerPath)) if (o is Mesh m) stored[m.name] = m;
        }

        /// <summary>Removes meshes not produced in this session (keeps the container main object).</summary>
        public static void EndSession()
        {
            if (stored == null) return;
            foreach (var kv in stored) if (!touched.Contains(kv.Key) && kv.Value != container) Object.DestroyImmediate(kv.Value, true);
            AssetDatabase.SaveAssets();
            stored = null;
        }

        public static Mesh Store(Mesh m, string name)
        {
            if (stored == null) BeginSession();
            m.name = name;
            touched.Add(name);
            if (stored.TryGetValue(name, out var existing) && existing != null)
            {
                EditorUtility.CopySerialized(m, existing);
                existing.name = name;
                Object.DestroyImmediate(m);
                return existing;
            }
            if (container == null) { AssetDatabase.CreateAsset(m, ContainerPath); container = m; }
            else AssetDatabase.AddObjectToAsset(m, ContainerPath);
            stored[name] = m;
            return m;
        }

        public static Mesh Cached(string name) { if (stored == null) BeginSession(); return touched.Contains(name) && stored.TryGetValue(name, out var m) ? m : null; }

        /// <summary>Flat-shaded triangle soup builder with sub-meshes.</summary>
        public sealed class Builder
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<List<int>> sub = new List<List<int>>();

            public int VertexCount => v.Count;

            List<int> Sub(int s) { while (sub.Count <= s) sub.Add(new List<int>()); return sub[s]; }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, int s = 0)
            {
                Vector3 nn = Vector3.Cross(b - a, c - a);
                if (nn.sqrMagnitude < 1e-14f) return;
                nn.Normalize();
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                n.Add(nn); n.Add(nn); n.Add(nn);
                uv.Add(new Vector2(a.x, a.z)); uv.Add(new Vector2(b.x, b.z)); uv.Add(new Vector2(c.x, c.z));
                var l = Sub(s); l.Add(i); l.Add(i + 1); l.Add(i + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int s = 0) { Tri(a, b, c, s); Tri(a, c, d, s); }

            public void SmoothVertex(Vector3 p, Vector3 normal, Vector2 t) { v.Add(p); n.Add(normal); uv.Add(t); }
            public void Index(int a, int b, int c, int s = 0) { var l = Sub(s); l.Add(a); l.Add(b); l.Add(c); }

            public void Box(Vector3 center, Vector3 size, Quaternion rot, int s = 0)
            {
                Vector3 h = size * 0.5f;
                Vector3[] p = new Vector3[8];
                for (int i = 0; i < 8; i++) p[i] = center + rot * new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
                Quad(p[0], p[2], p[3], p[1], s); // -z
                Quad(p[4], p[5], p[7], p[6], s); // +z
                Quad(p[0], p[4], p[6], p[2], s); // -x
                Quad(p[1], p[3], p[7], p[5], s); // +x
                Quad(p[2], p[6], p[7], p[3], s); // +y
                Quad(p[0], p[1], p[5], p[4], s); // -y
            }

            /// <summary>Beam between two points with a square cross-section.</summary>
            public void Beam(Vector3 a, Vector3 b, float width, int s = 0)
            {
                Vector3 d = b - a;
                if (d.sqrMagnitude < 1e-8f) return;
                var rot = Quaternion.LookRotation(d.normalized, Mathf.Abs(d.normalized.y) > 0.95f ? Vector3.forward : Vector3.up);
                Box((a + b) * 0.5f, new Vector3(width, width, d.magnitude), rot, s);
            }

            public void Cylinder(Vector3 a, Vector3 b, float r0, float r1, int sides, int s = 0, bool caps = true)
            {
                Vector3 d = b - a;
                if (d.sqrMagnitude < 1e-8f) return;
                var rot = Quaternion.LookRotation(d.normalized, Mathf.Abs(d.normalized.y) > 0.95f ? Vector3.forward : Vector3.up);
                for (int i = 0; i < sides; i++)
                {
                    float t0 = i * Mathf.PI * 2f / sides, t1 = (i + 1) * Mathf.PI * 2f / sides;
                    Vector3 o0 = rot * new Vector3(Mathf.Cos(t0), Mathf.Sin(t0), 0f), o1 = rot * new Vector3(Mathf.Cos(t1), Mathf.Sin(t1), 0f);
                    Vector3 p0 = a + o0 * r0, p1 = a + o1 * r0, q0 = b + o0 * r1, q1 = b + o1 * r1;
                    if (r1 > 1e-5f) Quad(p0, q0, q1, p1, s); else Tri(p0, b, p1, s);
                    if (caps) { Tri(a, p0, p1, s); if (r1 > 1e-5f) Tri(b, q1, q0, s); }
                }
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetUVs(0, uv);
                m.subMeshCount = Mathf.Max(1, sub.Count);
                for (int i = 0; i < sub.Count; i++) m.SetTriangles(sub[i], i, false);
                m.RecalculateBounds();
                return m;
            }
        }

        public static Mesh Cube()
        {
            var c = Cached("NUM_Cube"); if (c != null) return c;
            var b = new Builder(); b.Box(Vector3.zero, Vector3.one, Quaternion.identity);
            return Store(b.ToMesh("NUM_Cube"), "NUM_Cube");
        }

        public static Mesh Quad()
        {
            var c = Cached("NUM_Quad"); if (c != null) return c;
            var b = new Builder();
            b.Quad(new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f));
            return Store(b.ToMesh("NUM_Quad"), "NUM_Quad");
        }

        public static Mesh Disc(int segments = 24)
        {
            string name = "NUM_Disc" + segments;
            var c = Cached(name); if (c != null) return c;
            var b = new Builder();
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                b.Tri(Vector3.zero, new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * 0.5f, new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * 0.5f);
            }
            return Store(b.ToMesh(name), name);
        }

        public static Mesh Ring(float inner, int segments = 32)
        {
            string name = "NUM_Ring" + Mathf.RoundToInt(inner * 100) + "_" + segments;
            var c = Cached(name); if (c != null) return c;
            var b = new Builder();
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 o0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * 0.5f, o1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * 0.5f;
                b.Quad(o0 * inner * 2f, o1 * inner * 2f, o1, o0);
            }
            return Store(b.ToMesh(name), name);
        }

        public static Mesh Sphere()
        {
            var c = Cached("NUM_Sphere"); if (c != null) return c;
            var b = new Builder();
            int lat = 8, lon = 12;
            for (int i = 0; i < lat; i++)
            {
                float t0 = Mathf.PI * i / lat - Mathf.PI / 2f, t1 = Mathf.PI * (i + 1) / lat - Mathf.PI / 2f;
                for (int j = 0; j < lon; j++)
                {
                    float p0 = Mathf.PI * 2f * j / lon, p1 = Mathf.PI * 2f * (j + 1) / lon;
                    Vector3 a = S(t0, p0), bb = S(t0, p1), cc = S(t1, p1), d = S(t1, p0);
                    b.Quad(a, d, cc, bb);
                }
            }
            return Store(b.ToMesh("NUM_Sphere"), "NUM_Sphere");
        }

        static Vector3 S(float t, float p) { return new Vector3(Mathf.Cos(t) * Mathf.Cos(p), Mathf.Sin(t), Mathf.Cos(t) * Mathf.Sin(p)) * 0.5f; }

        /// <summary>Rounded rectangle slab in the XY plane, front face toward -Z.</summary>
        public static Mesh RoundedPanel(float w, float h, float depth, float r, int seg = 5)
        {
            string name = $"NUM_Panel_{w:0.###}_{h:0.###}_{depth:0.###}_{r:0.###}";
            var c = Cached(name); if (c != null) return c;
            r = Mathf.Min(r, Mathf.Min(w, h) * 0.5f - 0.0005f);
            var outline = new List<Vector2>();
            Vector2[] centers = { new Vector2(w / 2 - r, h / 2 - r), new Vector2(-w / 2 + r, h / 2 - r), new Vector2(-w / 2 + r, -h / 2 + r), new Vector2(w / 2 - r, -h / 2 + r) };
            for (int k = 0; k < 4; k++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = (k * 90f + i * 90f / seg) * Mathf.Deg2Rad;
                    outline.Add(centers[k] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            var b = new Builder();
            float zf = -depth / 2f, zb = depth / 2f;
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 p = outline[i], q = outline[(i + 1) % outline.Count];
                b.Tri(new Vector3(0, 0, zf), new Vector3(p.x, p.y, zf), new Vector3(q.x, q.y, zf));
                b.Tri(new Vector3(0, 0, zb), new Vector3(q.x, q.y, zb), new Vector3(p.x, p.y, zb));
                b.Quad(new Vector3(p.x, p.y, zf), new Vector3(p.x, p.y, zb), new Vector3(q.x, q.y, zb), new Vector3(q.x, q.y, zf));
            }
            return Store(b.ToMesh(name), name);
        }


        static List<Vector2> RoundedOutline(float w, float h, float r, int seg)
        {
            r = Mathf.Clamp(r, 0.0005f, Mathf.Min(w, h) * 0.5f - 0.0005f);
            var o = new List<Vector2>();
            Vector2[] c = { new Vector2(w / 2 - r, h / 2 - r), new Vector2(-w / 2 + r, h / 2 - r), new Vector2(-w / 2 + r, -h / 2 + r), new Vector2(w / 2 - r, -h / 2 + r) };
            for (int k = 0; k < 4; k++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = (k * 90f + i * 90f / seg) * Mathf.Deg2Rad;
                    o.Add(c[k] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            return o;
        }

        /// <summary>Push-button cap: rounded slab whose front face (toward -Z) is inset by a chamfer, so light catches
        /// the bevelled edge. Depth along Z, centred on the origin.</summary>
        public static Mesh BeveledPanel(float w, float h, float depth, float r, float bevel, int seg = 5)
        {
            string name = $"NUM_Bevel_{w:0.###}_{h:0.###}_{depth:0.###}_{r:0.###}_{bevel:0.###}";
            var cached = Cached(name); if (cached != null) return cached;
            var outer = RoundedOutline(w, h, r, seg);
            var inner = RoundedOutline(w - bevel * 2f, h - bevel * 2f, Mathf.Max(0.001f, r - bevel * 0.7f), seg);
            float zb = depth / 2f, zm = -depth / 2f + bevel * 0.8f, zf = -depth / 2f;
            var b = new Builder();
            int n = outer.Count;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 ob = new Vector3(outer[i].x, outer[i].y, zb), ob2 = new Vector3(outer[j].x, outer[j].y, zb);
                Vector3 om = new Vector3(outer[i].x, outer[i].y, zm), om2 = new Vector3(outer[j].x, outer[j].y, zm);
                Vector3 inf = new Vector3(inner[i].x, inner[i].y, zf), inf2 = new Vector3(inner[j].x, inner[j].y, zf);
                b.Quad(ob, om, om2, ob2);          // side wall
                b.Quad(om, inf, inf2, om2);        // chamfer
                b.Tri(new Vector3(0, 0, zf), inf2, inf);   // front face
                b.Tri(new Vector3(0, 0, zb), ob, ob2);     // back face
            }
            return Store(b.ToMesh(name), name);
        }
        /// <summary>Flat arrow (shaft + head) along +Z, length 1, lying in the XZ plane (two-sided).</summary>
        public static Mesh FlatArrow()
        {
            var c = Cached("NUM_FlatArrow"); if (c != null) return c;
            var b = new Builder();
            float sw = 0.12f, hw = 0.3f, hs = 0.62f;
            Vector3 a = new Vector3(-sw, 0, 0), bb = new Vector3(sw, 0, 0), cc = new Vector3(sw, 0, hs), d = new Vector3(-sw, 0, hs);
            b.Quad(a, d, cc, bb); b.Quad(a, bb, cc, d);
            Vector3 h0 = new Vector3(-hw, 0, hs), h1 = new Vector3(hw, 0, hs), tip = new Vector3(0, 0, 1f);
            b.Tri(h0, tip, h1); b.Tri(h0, h1, tip);
            return Store(b.ToMesh("NUM_FlatArrow"), "NUM_FlatArrow");
        }

        /// <summary>3D arrow along +Z: box shaft then pyramid head; total length 1 (scaled by z).</summary>
        public static Mesh SolidArrow()
        {
            var c = Cached("NUM_SolidArrow"); if (c != null) return c;
            var b = new Builder();
            b.Box(new Vector3(0, 0, 0.35f), new Vector3(0.08f, 0.08f, 0.7f), Quaternion.identity);
            b.Cylinder(new Vector3(0, 0, 0.7f), new Vector3(0, 0, 1f), 0.16f, 0f, 4);
            return Store(b.ToMesh("NUM_SolidArrow"), "NUM_SolidArrow");
        }

        /// <summary>Downward pointer triangle in the XY plane (two-sided), apex at (0,-0.5).</summary>
        public static Mesh Pointer()
        {
            var c = Cached("NUM_Pointer"); if (c != null) return c;
            var b = new Builder();
            Vector3 a = new Vector3(-0.5f, 0.5f, 0), bb = new Vector3(0.5f, 0.5f, 0), t = new Vector3(0, -0.5f, 0);
            b.Tri(a, bb, t); b.Tri(a, t, bb);
            return Store(b.ToMesh("NUM_Pointer"), "NUM_Pointer");
        }
    }
}