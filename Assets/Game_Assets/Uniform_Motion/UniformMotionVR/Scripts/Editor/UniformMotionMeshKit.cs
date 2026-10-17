using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>Flat-shaded procedural meshes (low-poly look) saved as assets under Generated/Meshes.</summary>
    public static class UniformMotionMeshKit
    {
        public sealed class Builder
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> t = new List<int>();

            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                n.Add(normal); n.Add(normal); n.Add(normal);
                uv.Add(new Vector2(a.x, a.y)); uv.Add(new Vector2(b.x, b.y)); uv.Add(new Vector2(c.x, c.y));
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetUVs(0, uv);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();
        static Mesh cube, sphere, cylinder, capsule, quad;

        public static void ResetCache() { Cache.Clear(); cube = sphere = cylinder = capsule = quad = null; }

        static Mesh Builtin(PrimitiveType type, ref Mesh cache)
        {
            if (cache != null) return cache;
            var go = GameObject.CreatePrimitive(type);
            cache = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return cache;
        }

        public static Mesh Cube => Builtin(PrimitiveType.Cube, ref cube);
        public static Mesh Sphere => Builtin(PrimitiveType.Sphere, ref sphere);
        public static Mesh Cylinder => Builtin(PrimitiveType.Cylinder, ref cylinder);
        public static Mesh Capsule => Builtin(PrimitiveType.Capsule, ref capsule);
        public static Mesh QuadMesh => Builtin(PrimitiveType.Quad, ref quad);

        public static Mesh Save(Mesh mesh, string name)
        {
            string folder = UniformMotionSourceAssetCatalog.Generated + "/Meshes";
            UniformMotionMaterialFactory.EnsureFolder(folder);
            string path = folder + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                mesh.name = name;
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            existing.Clear();
            existing.indexFormat = mesh.indexFormat;
            existing.SetVertices(mesh.vertices);
            existing.SetNormals(mesh.normals);
            existing.SetUVs(0, mesh.uv);
            existing.subMeshCount = mesh.subMeshCount;
            for (int i = 0; i < mesh.subMeshCount; i++) existing.SetTriangles(mesh.GetTriangles(i), i, true);
            existing.RecalculateBounds();
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        static Mesh Cached(string name, System.Func<Mesh> build)
        {
            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            m = Save(build(), name);
            Cache[name] = m;
            return m;
        }

        static string K(float f) { return Mathf.RoundToInt(f * 1000f).ToString(); }

        /// <summary>Rounded rectangle slab in the XY plane, thickness along Z.</summary>
        public static Mesh RoundedPanel(float w, float h, float d, float radius)
        {
            string name = "UM_Panel_" + K(w) + "x" + K(h) + "x" + K(d) + "r" + K(radius);
            return Cached(name, () =>
            {
                var b = new Builder();
                float rad = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f - 1e-4f);
                var outline = new List<Vector2>();
                const int seg = 5;
                Vector2[] c = { new Vector2(w / 2 - rad, h / 2 - rad), new Vector2(-w / 2 + rad, h / 2 - rad), new Vector2(-w / 2 + rad, -h / 2 + rad), new Vector2(w / 2 - rad, -h / 2 + rad) };
                for (int k = 0; k < 4; k++)
                    for (int i = 0; i <= seg; i++)
                    {
                        float a = (k * 90f + i * 90f / seg) * Mathf.Deg2Rad;
                        outline.Add(c[k] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad);
                    }
                float z0 = -d / 2, z1 = d / 2;
                for (int i = 0; i < outline.Count; i++)
                {
                    var p0 = outline[i];
                    var p1 = outline[(i + 1) % outline.Count];
                    b.Tri(new Vector3(0, 0, z0), new Vector3(p1.x, p1.y, z0), new Vector3(p0.x, p0.y, z0));
                    b.Tri(new Vector3(0, 0, z1), new Vector3(p0.x, p0.y, z1), new Vector3(p1.x, p1.y, z1));
                    b.Quad(new Vector3(p0.x, p0.y, z0), new Vector3(p1.x, p1.y, z0), new Vector3(p1.x, p1.y, z1), new Vector3(p0.x, p0.y, z1));
                }
                return b.ToMesh(name);
            });
        }

        /// <summary>Flat ring (annulus) in the XY plane facing -Z, inner radius 0 gives a disc.</summary>
        public static Mesh Ring(float inner, float outer, int segments = 40)
        {
            string name = "UM_Ring_" + K(inner) + "_" + K(outer) + "_" + segments;
            return Cached(name, () =>
            {
                var b = new Builder();
                for (int i = 0; i < segments; i++)
                {
                    float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                    Vector3 o0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0)) * outer, o1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1)) * outer;
                    if (inner <= 1e-4f) b.Tri(Vector3.zero, o1, o0);
                    else
                    {
                        Vector3 i0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0)) * inner, i1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1)) * inner;
                        b.Quad(i1, o1, o0, i0);
                    }
                }
                return b.ToMesh(name);
            });
        }

        /// <summary>Regular prism (octagon platform etc.) of radius r and height h, centred on Y.</summary>
        public static Mesh Prism(int sides, float r, float h)
        {
            string name = "UM_Prism_" + sides + "_" + K(r) + "_" + K(h);
            return Cached(name, () =>
            {
                var b = new Builder();
                float y0 = -h / 2, y1 = h / 2;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = (i + 0.5f) * Mathf.PI * 2f / sides, a1 = (i + 1.5f) * Mathf.PI * 2f / sides;
                    Vector3 p0 = new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r), p1 = new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
                    b.Tri(new Vector3(0, y1, 0), p1 + Vector3.up * y1, p0 + Vector3.up * y1);
                    b.Tri(new Vector3(0, y0, 0), p0 + Vector3.up * y0, p1 + Vector3.up * y0);
                    b.Quad(p0 + Vector3.up * y0, p0 + Vector3.up * y1, p1 + Vector3.up * y1, p1 + Vector3.up * y0);
                }
                return b.ToMesh(name);
            });
        }

        /// <summary>Flat arrow along +Z from 0 to 1 (unit length), width in X, slight thickness in Y.</summary>
        public static Mesh Arrow(float width, float headLength)
        {
            string name = "UM_Arrow_" + K(width) + "_" + K(headLength);
            return Cached(name, () =>
            {
                var b = new Builder();
                float s = width * 0.32f, hw = width * 0.5f, th = 0.012f, hz = 1f - headLength;
                Vector3[] top = { new Vector3(-s, th, 0), new Vector3(s, th, 0), new Vector3(s, th, hz), new Vector3(hw, th, hz), new Vector3(0, th, 1), new Vector3(-hw, th, hz), new Vector3(-s, th, hz) };
                b.Quad(top[0], top[6], top[2], top[1]);
                b.Tri(top[5], top[4], top[3]);
                Vector3 dn = new Vector3(0, -2 * th, 0);
                b.Quad(top[1] + dn, top[2] + dn, top[6] + dn, top[0] + dn);
                b.Tri(top[3] + dn, top[4] + dn, top[5] + dn);
                for (int i = 0; i < top.Length; i++)
                {
                    var a = top[i];
                    var c = top[(i + 1) % top.Length];
                    b.Quad(a, c, c + dn, a + dn);
                }
                return b.ToMesh(name);
            });
        }

        /// <summary>Waving pennant flag in the XY plane (attached at x = 0).</summary>
        public static Mesh Flag(float w, float h)
        {
            string name = "UM_Flag_" + K(w) + "_" + K(h);
            return Cached(name, () =>
            {
                var b = new Builder();
                const int seg = 4;
                for (int i = 0; i < seg; i++)
                {
                    float x0 = w * i / seg, x1 = w * (i + 1) / seg;
                    float z0 = Mathf.Sin(i * 1.4f) * 0.06f, z1 = Mathf.Sin((i + 1) * 1.4f) * 0.06f;
                    float t0 = h * (1f - 0.35f * i / seg) * 0.5f, t1 = h * (1f - 0.35f * (i + 1) / seg) * 0.5f;
                    var a = new Vector3(x0, -t0, z0); var c = new Vector3(x1, -t1, z1); var d = new Vector3(x1, t1, z1); var e = new Vector3(x0, t0, z0);
                    b.Quad(a, e, d, c);
                    b.Quad(a, c, d, e);
                }
                return b.ToMesh(name);
            });
        }

        /// <summary>Faceted cone pointing down -Y (the "active target" pointer).</summary>
        public static Mesh DownCone(float r, float h, int sides = 6)
        {
            string name = "UM_Cone_" + K(r) + "_" + K(h) + "_" + sides;
            return Cached(name, () =>
            {
                var b = new Builder();
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                    Vector3 p0 = new Vector3(Mathf.Cos(a0) * r, h, Mathf.Sin(a0) * r), p1 = new Vector3(Mathf.Cos(a1) * r, h, Mathf.Sin(a1) * r);
                    b.Tri(Vector3.zero, p0, p1);
                    b.Tri(new Vector3(0, h, 0), p1, p0);
                }
                return b.ToMesh(name);
            });
        }
    }
}