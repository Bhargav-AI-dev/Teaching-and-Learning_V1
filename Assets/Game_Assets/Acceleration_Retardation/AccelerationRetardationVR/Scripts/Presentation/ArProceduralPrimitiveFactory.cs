using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Procedural low-poly meshes: lathes (cylinders, cones, ogives), boxes, bevelled boxes, rings, arrows, mountains, pines.</summary>
    public static class ArProceduralPrimitiveFactory
    {
        // ------------------------------------------------------------------ lathe family (axis = +Y, base at y = 0 unless stated)
        /// <summary>Surface of revolution through the profile (x = radius, y = height), bottom to top.</summary>
        public static Mesh Lathe(string name, IList<Vector2> profile, int segments, bool smooth, int submesh = 0)
        {
            var b = new ArMeshBuilder();
            AddLathe(b, profile, segments, smooth, submesh, Matrix4x4.identity);
            return b.ToMesh(name);
        }

        public static void AddLathe(ArMeshBuilder b, IList<Vector2> profile, int segments, bool smooth, int submesh, Matrix4x4 m)
        {
            int n = Mathf.Max(3, segments);
            var segNormal = new Vector2[profile.Count - 1];
            for (int i = 0; i < profile.Count - 1; i++)
            {
                Vector2 d = profile[i + 1] - profile[i];
                var nrm = new Vector2(d.y, -d.x);
                segNormal[i] = nrm.sqrMagnitude > 1e-12f ? nrm.normalized : Vector2.right;
            }
            Func<int, int, Vector3> pos = (k, j) =>
            {
                float a = (float)j / n * Mathf.PI * 2f;
                return m.MultiplyPoint3x4(new Vector3(profile[k].x * Mathf.Cos(a), profile[k].y, profile[k].x * Mathf.Sin(a)));
            };
            Func<int, int, int, Vector3> nor = (seg, ring, j) =>
            {
                float a = (float)j / n * Mathf.PI * 2f;
                Vector2 pn = segNormal[seg];
                if (smooth)
                {
                    int other = ring == seg ? seg - 1 : seg + 1;
                    if (other >= 0 && other < segNormal.Length) pn = (pn + segNormal[other]).normalized;
                }
                return m.MultiplyVector(new Vector3(pn.x * Mathf.Cos(a), pn.y, pn.x * Mathf.Sin(a))).normalized;
            };
            for (int i = 0; i < profile.Count - 1; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    Vector3 p00 = pos(i, j), p01 = pos(i, j + 1), p10 = pos(i + 1, j), p11 = pos(i + 1, j + 1);
                    if (smooth)
                        b.SmoothQuad(p00, p01, p11, p10, nor(i, i, j), nor(i, i, j + 1), nor(i, i + 1, j + 1), nor(i, i + 1, j), submesh);
                    else
                    {
                        Vector3 fn = nor(i, i, j) + nor(i, i, j + 1);
                        b.Quad(p00, p01, p11, p10, fn.normalized, submesh);
                    }
                }
            }
        }

        /// <summary>Capped cylinder, base at y = 0.</summary>
        public static Mesh Cylinder(string name, float radius, float height, int segments, bool smooth = true, bool capBottom = true, bool capTop = true)
        {
            var prof = new List<Vector2>();
            if (capBottom) prof.Add(new Vector2(0f, 0f));
            prof.Add(new Vector2(radius, 0f));
            prof.Add(new Vector2(radius, height));
            if (capTop) prof.Add(new Vector2(0f, height));
            var b = new ArMeshBuilder();
            int n = Mathf.Max(3, segments);
            for (int i = 0; i < prof.Count - 1; i++)
            {
                var seg = new List<Vector2> { prof[i], prof[i + 1] };
                AddLathe(b, seg, n, smooth && Mathf.Abs(prof[i].x - prof[i + 1].x) < 1e-5f, 0, Matrix4x4.identity);
            }
            return b.ToMesh(name);
        }

        /// <summary>Cone from a base ring at y = 0 to a tip at y = height.</summary>
        public static Mesh Cone(string name, float radius, float height, int segments, bool capBase = true, bool smooth = true)
        {
            var b = new ArMeshBuilder();
            AddLathe(b, new[] { new Vector2(radius, 0f), new Vector2(0f, height) }, segments, smooth, 0, Matrix4x4.identity);
            if (capBase) AddLathe(b, new[] { new Vector2(0f, 0f), new Vector2(radius, 0f) }, segments, false, 0, Matrix4x4.identity);
            return b.ToMesh(name);
        }

        /// <summary>Nose-cone ogive: smooth curve from the base ring to a point.</summary>
        public static Mesh Ogive(string name, float radius, float height, int segments, int rings = 6)
        {
            var prof = new List<Vector2>();
            for (int i = 0; i <= rings; i++)
            {
                float t = (float)i / rings;
                float r = radius * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t * 0.98f)) * (1f - 0.1f * t * t);
                if (i == rings) r = 0f;
                prof.Add(new Vector2(r, t * height));
            }
            return Lathe(name, prof, segments, true);
        }

        /// <summary>Rounded dome (hemisphere-like) with base at y = 0.</summary>
        public static Mesh Dome(string name, float radius, float height, int segments, int rings = 5)
        {
            var prof = new List<Vector2>();
            for (int i = 0; i <= rings; i++)
            {
                float t = (float)i / rings * Mathf.PI * 0.5f;
                prof.Add(new Vector2(Mathf.Cos(t) * radius, Mathf.Sin(t) * height));
            }
            return Lathe(name, prof, segments, true);
        }

        /// <summary>Dome with a closed base disc (no see-through from below).</summary>
        public static Mesh ClosedDome(string name, float radius, float height, int segments, int rings)
        {
            var b = new ArMeshBuilder();
            var prof = new List<Vector2>();
            for (int i = 0; i <= rings; i++)
            {
                float t = (float)i / rings * Mathf.PI * 0.5f;
                prof.Add(new Vector2(Mathf.Cos(t) * radius, Mathf.Sin(t) * height));
            }
            AddLathe(b, prof, segments, true, 0, Matrix4x4.identity);
            AddLathe(b, new[] { new Vector2(0f, 0f), new Vector2(radius, 0f) }, segments, false, 0, Matrix4x4.identity);
            return b.ToMesh(name);
        }

        /// <summary>Flat annulus (y = 0, facing up). inner = 0 gives a disc.</summary>
        public static Mesh Annulus(string name, float inner, float outer, int segments)
        {
            var b = new ArMeshBuilder();
            AddLathe(b, new[] { new Vector2(outer, 0f), new Vector2(inner, 0f) }, segments, false, 0, Matrix4x4.identity);
            return b.ToMesh(name);
        }

        // ------------------------------------------------------------------ boxes
        public static Mesh Box(string name, Vector3 size)
        {
            var b = new ArMeshBuilder();
            AddBox(b, Vector3.zero, size, 0);
            return b.ToMesh(name);
        }

        public static void AddBox(ArMeshBuilder b, Vector3 center, Vector3 size, int submesh)
        {
            Vector3 h = size * 0.5f;
            for (int axis = 0; axis < 3; axis++)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 nrm = Vector3.zero; nrm[axis] = s;
                    int u = (axis + 1) % 3, v = (axis + 2) % 3;
                    Vector3 c = center + Vector3.Scale(nrm, h);
                    Vector3 du = Vector3.zero; du[u] = h[u];
                    Vector3 dv = Vector3.zero; dv[v] = h[v];
                    b.Quad(c - du - dv, c + du - dv, c + du + dv, c - du + dv, nrm, submesh);
                }
            }
        }

        /// <summary>Box with chamfered edges and corners (flat shaded), centred on the origin.</summary>
        public static Mesh BeveledBox(string name, Vector3 size, float bevel)
        {
            var b = new ArMeshBuilder();
            AddBeveledBox(b, Vector3.zero, size, bevel, 0);
            return b.ToMesh(name);
        }

        public static void AddBeveledBox(ArMeshBuilder b, Vector3 center, Vector3 size, float bevel, int submesh)
        {
            Vector3 h = size * 0.5f;
            float bv = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.95f);
            for (int sx = -1; sx <= 1; sx++)
                for (int sy = -1; sy <= 1; sy++)
                    for (int sz = -1; sz <= 1; sz++)
                    {
                        int nz = (sx != 0 ? 1 : 0) + (sy != 0 ? 1 : 0) + (sz != 0 ? 1 : 0);
                        if (nz == 0) continue;
                        var s = new Vector3(sx, sy, sz);
                        Vector3 nrm = s.normalized;
                        if (nz == 1)
                        {
                            int axis = sx != 0 ? 0 : (sy != 0 ? 1 : 2);
                            int u = (axis + 1) % 3, v = (axis + 2) % 3;
                            Vector3 c = Vector3.zero; c[axis] = s[axis] * h[axis];
                            Vector3 du = Vector3.zero; du[u] = h[u] - bv;
                            Vector3 dv = Vector3.zero; dv[v] = h[v] - bv;
                            b.Quad(center + c - du - dv, center + c + du - dv, center + c + du + dv, center + c - du + dv, nrm, submesh);
                        }
                        else if (nz == 2)
                        {
                            int free = sx == 0 ? 0 : (sy == 0 ? 1 : 2);
                            int a1 = (free + 1) % 3, a2 = (free + 2) % 3;
                            Vector3 p1 = Vector3.zero, p2 = Vector3.zero;
                            p1[a1] = s[a1] * h[a1]; p1[a2] = s[a2] * (h[a2] - bv);
                            p2[a1] = s[a1] * (h[a1] - bv); p2[a2] = s[a2] * h[a2];
                            Vector3 df = Vector3.zero; df[free] = h[free] - bv;
                            b.Quad(center + p1 - df, center + p1 + df, center + p2 + df, center + p2 - df, nrm, submesh);
                        }
                        else
                        {
                            Vector3 pa = new Vector3(s.x * h.x, s.y * (h.y - bv), s.z * (h.z - bv));
                            Vector3 pb = new Vector3(s.x * (h.x - bv), s.y * h.y, s.z * (h.z - bv));
                            Vector3 pc = new Vector3(s.x * (h.x - bv), s.y * (h.y - bv), s.z * h.z);
                            b.FlatTri(center + pa, center + pb, center + pc, nrm, submesh);
                        }
                    }
        }

        /// <summary>Quad in the XY plane facing -Z (towards a viewer at negative z looking along +Z).</summary>
        public static Mesh Quad(string name, float width, float height)
        {
            var b = new ArMeshBuilder();
            float hx = width * 0.5f, hy = height * 0.5f;
            b.Quad(new Vector3(-hx, -hy, 0), new Vector3(hx, -hy, 0), new Vector3(hx, hy, 0), new Vector3(-hx, hy, 0), Vector3.back);
            return b.ToMesh(name);
        }

        // ------------------------------------------------------------------ extrusions
        /// <summary>Extrudes a convex polygon (XY plane) along Z by thickness (centred), front face toward -Z.</summary>
        public static void AddExtrudedConvex(ArMeshBuilder b, IList<Vector2> poly, float thickness, int submesh, Matrix4x4 m)
        {
            float hz = thickness * 0.5f;
            int n = poly.Count;
            Vector3 centroid = Vector3.zero;
            for (int i = 0; i < n; i++) centroid += new Vector3(poly[i].x, poly[i].y, 0f);
            centroid /= n;
            for (int i = 1; i + 1 < n; i++)
            {
                Vector3 a = new Vector3(poly[0].x, poly[0].y, 0), c1 = new Vector3(poly[i].x, poly[i].y, 0), c2 = new Vector3(poly[i + 1].x, poly[i + 1].y, 0);
                Vector3 zf = new Vector3(0, 0, -hz), zb = new Vector3(0, 0, hz);
                b.FlatTri(m.MultiplyPoint3x4(a + zf), m.MultiplyPoint3x4(c1 + zf), m.MultiplyPoint3x4(c2 + zf), m.MultiplyVector(Vector3.back), submesh);
                b.FlatTri(m.MultiplyPoint3x4(a + zb), m.MultiplyPoint3x4(c1 + zb), m.MultiplyPoint3x4(c2 + zb), m.MultiplyVector(Vector3.forward), submesh);
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 p = poly[i], q = poly[(i + 1) % n];
                Vector3 pf = new Vector3(p.x, p.y, -hz), qf = new Vector3(q.x, q.y, -hz), pb = new Vector3(p.x, p.y, hz), qb = new Vector3(q.x, q.y, hz);
                Vector3 mid = (pf + qb) * 0.5f;
                Vector3 outward = new Vector3(mid.x - centroid.x, mid.y - centroid.y, 0f);
                b.Quad(m.MultiplyPoint3x4(pf), m.MultiplyPoint3x4(qf), m.MultiplyPoint3x4(qb), m.MultiplyPoint3x4(pb), m.MultiplyVector(outward).normalized, submesh);
            }
        }

        /// <summary>Solid arrow in the XY plane pointing +Y: shaft plus head, thickness along Z.</summary>
        public static Mesh Arrow(string name, float shaftWidth, float shaftLength, float headWidth, float headLength, float thickness)
        {
            var b = new ArMeshBuilder();
            float sw = shaftWidth * 0.5f;
            AddExtrudedConvex(b, new[] { new Vector2(-sw, 0f), new Vector2(sw, 0f), new Vector2(sw, shaftLength), new Vector2(-sw, shaftLength) }, thickness, 0, Matrix4x4.identity);
            float hw = headWidth * 0.5f;
            AddExtrudedConvex(b, new[] { new Vector2(-hw, shaftLength), new Vector2(hw, shaftLength), new Vector2(0f, shaftLength + headLength) }, thickness, 0, Matrix4x4.identity);
            return b.ToMesh(name);
        }

        // ------------------------------------------------------------------ landscape
        /// <summary>Faceted mountain with a ridged crown. Deterministic from the seed. Base at y = 0.</summary>
        public static Mesh Peak(string name, float baseRadius, float height, int seed, int ringSegments = 9)
        {
            var rng = new System.Random(seed);
            var b = new ArMeshBuilder();
            int rings = 3;
            var ringPts = new Vector3[rings + 1][];
            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;
                int count = ringSegments;
                ringPts[r] = new Vector3[count];
                for (int k = 0; k < count; k++)
                {
                    float ang = ((float)k / count + (float)(rng.NextDouble() - 0.5) * 0.08f) * Mathf.PI * 2f;
                    float rad = baseRadius * (1f - t) * (0.78f + 0.44f * (float)rng.NextDouble()) * (r == rings ? 0f : 1f);
                    float y = height * Mathf.Pow(t, 0.9f) * (0.85f + 0.3f * (float)rng.NextDouble());
                    if (r == 0) y = 0f;
                    if (r == rings) y = height;
                    ringPts[r][k] = new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad);
                }
            }
            ringPts[rings][0] += new Vector3(baseRadius * 0.12f, -height * 0.05f, 0f);
            for (int r = 0; r < rings; r++)
                for (int k = 0; k < ringSegments; k++)
                {
                    int k2 = (k + 1) % ringSegments;
                    Vector3 a = ringPts[r][k], c = ringPts[r][k2], d = ringPts[r + 1][k2], e = ringPts[r + 1][k];
                    Vector3 mid = (a + c + d + e) * 0.25f;
                    Vector3 hint = new Vector3(mid.x, Mathf.Max(0.3f * baseRadius, 0f), mid.z);
                    b.FlatTri(a, c, d, hint);
                    b.FlatTri(a, d, e, hint);
                }
            return b.ToMesh(name);
        }

        /// <summary>Pine: sub-mesh 0 = trunk, sub-mesh 1 = three stacked foliage cones. Base at y = 0.</summary>
        public static Mesh Pine(string name, float height)
        {
            var b = new ArMeshBuilder();
            float trunkH = height * 0.2f;
            AddLathe(b, new[] { new Vector2(height * 0.045f, 0f), new Vector2(height * 0.045f, trunkH) }, 5, false, 0, Matrix4x4.identity);
            for (int i = 0; i < 3; i++)
            {
                float y0 = trunkH * 0.6f + i * height * 0.22f;
                float r = height * (0.27f - i * 0.065f);
                float h = height * (0.42f - i * 0.04f);
                AddLathe(b, new[] { new Vector2(r, y0), new Vector2(0f, y0 + h) }, 7, false, 1, Matrix4x4.identity);
                AddLathe(b, new[] { new Vector2(0f, y0), new Vector2(r, y0) }, 7, false, 1, Matrix4x4.identity);
            }
            return b.ToMesh(name);
        }

        /// <summary>Soft puffy cloud: a few merged domes.</summary>
        public static Mesh Cloud(string name, int seed)
        {
            var rng = new System.Random(seed);
            var b = new ArMeshBuilder();
            var dome = ClosedDome("d", 1f, 0.75f, 8, 3);
            int puffs = 5;
            for (int i = 0; i < puffs; i++)
            {
                float x = (i - (puffs - 1) * 0.5f) * 0.9f;
                float s = 0.8f + 0.5f * (float)rng.NextDouble();
                if (Mathf.Abs(x) < 0.5f) s += 0.35f;
                b.Append(dome, Matrix4x4.TRS(new Vector3(x, 0f, (float)(rng.NextDouble() - 0.5) * 0.4f), Quaternion.identity, new Vector3(s, s * 0.9f, s)));
            }
            UnityEngine.Object.DestroyImmediate(dome);
            return b.ToMesh(name);
        }
    }
}
