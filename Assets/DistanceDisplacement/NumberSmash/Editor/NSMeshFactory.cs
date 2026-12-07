using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DistanceDisplacement.NumberSmash.Editor
{
    /// <summary>Procedural low-poly meshes for the scene builder (flat shaded where it reads as "low poly").</summary>
    public static partial class NSMeshFactory
    {
        // ------------------------------------------------------------------ building blocks
        sealed class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<List<int>> sub = new List<List<int>> { new List<int>() };
            /// <summary>Box-projected UVs in metres (top: xz, sides: along the face) instead of the plain xz projection.</summary>
            public bool boxUv;

            public void Tri(Vector3 a, Vector3 b, Vector3 c, int submesh = 0)
            {
                var normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-12f) return;
                normal.Normalize();
                while (sub.Count <= submesh) sub.Add(new List<int>());
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                n.Add(normal); n.Add(normal); n.Add(normal);
                if (boxUv)
                {
                    float ax = Mathf.Abs(normal.x), ay = Mathf.Abs(normal.y), az = Mathf.Abs(normal.z);
                    if (ay >= ax && ay >= az) { uv.Add(new Vector2(a.x, a.z)); uv.Add(new Vector2(b.x, b.z)); uv.Add(new Vector2(c.x, c.z)); }
                    else if (ax >= az) { uv.Add(new Vector2(a.z, a.y)); uv.Add(new Vector2(b.z, b.y)); uv.Add(new Vector2(c.z, c.y)); }
                    else { uv.Add(new Vector2(a.x, a.y)); uv.Add(new Vector2(b.x, b.y)); uv.Add(new Vector2(c.x, c.y)); }
                }
                else { uv.Add(new Vector2(a.x, a.z)); uv.Add(new Vector2(b.x, b.z)); uv.Add(new Vector2(c.x, c.z)); }
                sub[submesh].Add(i); sub[submesh].Add(i + 1); sub[submesh].Add(i + 2);
            }

            /// <summary>Quad a-b-c-d in clockwise order as seen from the visible side (Unity winding).</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int submesh = 0)
            {
                Tri(a, b, c, submesh);
                Tri(a, c, d, submesh);
            }

            public void Box(Vector3 centre, Vector3 size, int submesh = 0)
            {
                Vector3 h = size * 0.5f;
                Vector3 p000 = centre + new Vector3(-h.x, -h.y, -h.z), p100 = centre + new Vector3(h.x, -h.y, -h.z);
                Vector3 p010 = centre + new Vector3(-h.x, h.y, -h.z), p110 = centre + new Vector3(h.x, h.y, -h.z);
                Vector3 p001 = centre + new Vector3(-h.x, -h.y, h.z), p101 = centre + new Vector3(h.x, -h.y, h.z);
                Vector3 p011 = centre + new Vector3(-h.x, h.y, h.z), p111 = centre + new Vector3(h.x, h.y, h.z);
                Quad(p000, p010, p110, p100, submesh); // -Z
                Quad(p101, p111, p011, p001, submesh); // +Z
                Quad(p001, p011, p010, p000, submesh); // -X
                Quad(p100, p110, p111, p101, submesh); // +X
                Quad(p010, p011, p111, p110, submesh); // +Y
                Quad(p001, p000, p100, p101, submesh); // -Y
            }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetUVs(0, uv);
                m.subMeshCount = sub.Count;
                for (int i = 0; i < sub.Count; i++) m.SetTriangles(sub[i], i);
                m.RecalculateBounds();
                m.RecalculateTangents();
                return m;
            }
        }

        // ------------------------------------------------------------------ primitives
        public static Mesh Box(string name, Vector3 size)
        {
            var b = new Builder();
            b.Box(Vector3.zero, size);
            return b.Build(name);
        }

        /// <summary>Vertical quad facing -Z (toward a viewer standing at -Z).</summary>
        public static Mesh Quad(string name, float w, float h)
        {
            var b = new Builder();
            float x = w * 0.5f, y = h * 0.5f;
            b.Quad(new Vector3(-x, -y, 0), new Vector3(-x, y, 0), new Vector3(x, y, 0), new Vector3(x, -y, 0));
            return b.Build(name);
        }

        /// <summary>Rectangular frame (window rim) in the XY plane, facing -Z, with depth.</summary>
        public static Mesh Frame(string name, float w, float h, float border, float depth)
        {
            var b = new Builder();
            float x = w * 0.5f, y = h * 0.5f;
            b.Box(new Vector3(0, y - border * 0.5f, 0), new Vector3(w, border, depth));
            b.Box(new Vector3(0, -y + border * 0.5f, 0), new Vector3(w, border, depth));
            b.Box(new Vector3(-x + border * 0.5f, 0, 0), new Vector3(border, h - 2 * border, depth));
            b.Box(new Vector3(x - border * 0.5f, 0, 0), new Vector3(border, h - 2 * border, depth));
            return b.Build(name);
        }

        /// <summary>Flat disc in the XZ plane facing up.</summary>
        public static Mesh Disc(string name, float radius, int segments)
        {
            var b = new Builder();
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                b.Tri(Vector3.zero, new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * radius, new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * radius);
            }
            return b.Build(name);
        }

        /// <summary>Flat annulus in the XZ plane facing up.</summary>
        public static Mesh Ring(string name, float inner, float outer, int segments)
        {
            var b = new Builder();
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                b.Quad(d0 * inner, d1 * inner, d1 * outer, d0 * outer);
            }
            return b.Build(name);
        }

        /// <summary>Torus standing in the XY plane (portal ring), low poly.</summary>
        public static Mesh Torus(string name, float radius, float tube, int segments, int sides)
        {
            var b = new Builder();
            for (int i = 0; i < segments; i++)
                for (int j = 0; j < sides; j++)
                {
                    b.Quad(TorusPoint(radius, tube, i, j, segments, sides), TorusPoint(radius, tube, i + 1, j, segments, sides),
                           TorusPoint(radius, tube, i + 1, j + 1, segments, sides), TorusPoint(radius, tube, i, j + 1, segments, sides));
                }
            return b.Build(name);
        }

        static Vector3 TorusPoint(float r, float t, int i, int j, int seg, int sides)
        {
            float a = i * Mathf.PI * 2f / seg, c = j * Mathf.PI * 2f / sides;
            var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
            return dir * (r + t * Mathf.Cos(c)) + Vector3.forward * (t * Mathf.Sin(c));
        }

        /// <summary>Frustum/cylinder along +Y from y=0 to y=height.</summary>
        public static Mesh Frustum(string name, float bottomRadius, float topRadius, float height, int segments, bool caps = true)
        {
            var b = new Builder();
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                var up = Vector3.up * height;
                b.Quad(d0 * bottomRadius, d0 * topRadius + up, d1 * topRadius + up, d1 * bottomRadius);
                if (caps)
                {
                    if (topRadius > 0f) b.Tri(up, d1 * topRadius + up, d0 * topRadius + up);
                    if (bottomRadius > 0f) b.Tri(Vector3.zero, d0 * bottomRadius, d1 * bottomRadius);
                }
            }
            return b.Build(name);
        }

        /// <summary>Floating-island rock body: irregular cone hanging below y=0, flat shaded.</summary>
        public static Mesh IslandRock(string name, float radius, float depth, int segments, int rings, int seed)
        {
            var rng = new System.Random(seed);
            var grid = new Vector3[rings + 1, segments];
            for (int r = 0; r <= rings; r++)
            {
                float k = (float)r / rings;
                float rad = radius * Mathf.Pow(1f - k, 0.85f);
                float y = -depth * k;
                for (int s = 0; s < segments; s++)
                {
                    float a = s * Mathf.PI * 2f / segments + (float)(rng.NextDouble() - 0.5) * 0.12f;
                    float jitter = r == 0 ? 1f : 0.82f + 0.3f * (float)rng.NextDouble();
                    float yj = r == 0 ? 0f : (float)(rng.NextDouble() - 0.5) * depth * 0.06f;
                    grid[r, s] = new Vector3(Mathf.Cos(a) * rad * jitter, y + yj, Mathf.Sin(a) * rad * jitter);
                }
            }
            var b = new Builder();
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    int s1 = (s + 1) % segments;
                    b.Quad(grid[r, s], grid[r, s1], grid[r + 1, s1], grid[r + 1, s]);
                }
            var tip = new Vector3(0, -depth * 1.08f, 0);
            for (int s = 0; s < segments; s++) b.Tri(grid[rings, s], grid[rings, (s + 1) % segments], tip);
            // top cap
            for (int s = 0; s < segments; s++) b.Tri(Vector3.zero, grid[0, (s + 1) % segments], grid[0, s]);
            return b.Build(name);
        }

        /// <summary>Low-poly blob (icosahedron with jitter), flat shaded: rocks, bushes, cloud puffs.</summary>
        public static Mesh Blob(string name, float radius, float jitter, int seed, int subdivisions = 1)
        {
            var rng = new System.Random(seed);
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            var faces = new List<int[]>
            {
                new[] {0, 11, 5}, new[] {0, 5, 1}, new[] {0, 1, 7}, new[] {0, 7, 10}, new[] {0, 10, 11},
                new[] {1, 5, 9}, new[] {5, 11, 4}, new[] {11, 10, 2}, new[] {10, 7, 6}, new[] {7, 1, 8},
                new[] {3, 9, 4}, new[] {3, 4, 2}, new[] {3, 2, 6}, new[] {3, 6, 8}, new[] {3, 8, 9},
                new[] {4, 9, 5}, new[] {2, 4, 11}, new[] {6, 2, 10}, new[] {8, 6, 7}, new[] {9, 8, 1}
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;
            for (int s = 0; s < subdivisions; s++)
            {
                var cache = new Dictionary<long, int>();
                var next = new List<int[]>();
                foreach (var f in faces)
                {
                    int a = Mid(verts, cache, f[0], f[1]), b = Mid(verts, cache, f[1], f[2]), c = Mid(verts, cache, f[2], f[0]);
                    next.Add(new[] { f[0], a, c }); next.Add(new[] { f[1], b, a }); next.Add(new[] { f[2], c, b }); next.Add(new[] { a, b, c });
                }
                faces = next;
            }
            for (int i = 0; i < verts.Count; i++)
                verts[i] = verts[i] * radius * (1f + jitter * (float)(rng.NextDouble() * 2.0 - 1.0));
            var bld = new Builder();
            foreach (var f in faces) bld.Tri(verts[f[0]], verts[f[1]], verts[f[2]]);
            return bld.Build(name);
        }

        static int Mid(List<Vector3> verts, Dictionary<long, int> cache, int a, int b)
        {
            long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
            int idx;
            if (cache.TryGetValue(key, out idx)) return idx;
            verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
            idx = verts.Count - 1;
            cache[key] = idx;
            return idx;
        }

        /// <summary>Elongated octahedral crystal along +Y.</summary>
        public static Mesh Crystal(string name, float radius, float height, int sides = 6)
        {
            var b = new Builder();
            var top = Vector3.up * height;
            var bottom = Vector3.down * height * 0.25f;
            float mid = height * 0.55f;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                var p0 = new Vector3(Mathf.Cos(a0) * radius, mid, Mathf.Sin(a0) * radius);
                var p1 = new Vector3(Mathf.Cos(a1) * radius, mid, Mathf.Sin(a1) * radius);
                var q0 = new Vector3(p0.x, 0, p0.z);
                var q1 = new Vector3(p1.x, 0, p1.z);
                b.Tri(top, p1, p0);
                b.Quad(q0, p0, p1, q1);
                b.Tri(bottom, q0, q1);
            }
            return b.Build(name);
        }

        /// <summary>Flat strip 1 m long along +Z, 1 m wide along X, pivot at the start, facing up.</summary>
        public static Mesh Strip(string name)
        {
            var b = new Builder();
            b.Quad(new Vector3(-0.5f, 0, 0), new Vector3(-0.5f, 0, 1), new Vector3(0.5f, 0, 1), new Vector3(0.5f, 0, 0));
            return b.Build(name);
        }

        /// <summary>Flat arrowhead pointing +Z, base at z=0 (width 1), tip at z=1, facing up.</summary>
        public static Mesh ArrowHead(string name)
        {
            var b = new Builder();
            b.Tri(new Vector3(-0.5f, 0, 0), new Vector3(0, 0, 1), new Vector3(0.5f, 0, 0));
            return b.Build(name);
        }

        /// <summary>Flat chevron (V) pointing +Z, facing up.</summary>
        public static Mesh Chevron(string name, float size, float thickness)
        {
            var b = new Builder();
            float s = size * 0.5f, t = thickness;
            var tip = new Vector3(0, 0, s);
            var tipIn = new Vector3(0, 0, s - t * 1.4f);
            var l = new Vector3(-s, 0, -s * 0.2f);
            var lIn = new Vector3(-s + t, 0, -s * 0.2f - t * 0.4f);
            var r = new Vector3(s, 0, -s * 0.2f);
            var rIn = new Vector3(s - t, 0, -s * 0.2f - t * 0.4f);
            b.Quad(lIn, l, tip, tipIn);
            b.Quad(tipIn, tip, r, rIn);
            return b.Build(name);
        }

        /// <summary>Thin triangular glass shard (unit size).</summary>
        public static Mesh Shard(string name)
        {
            var b = new Builder();
            var a = new Vector3(-0.5f, -0.4f, 0); var c = new Vector3(0.5f, -0.3f, 0); var d = new Vector3(0.05f, 0.6f, 0);
            var z = new Vector3(0, 0, 0.06f);
            b.Tri(a, d, c);
            b.Tri(a + z, c + z, d + z);
            b.Quad(a, a + z, d + z, d);
            b.Quad(d, d + z, c + z, c);
            b.Quad(c, c + z, a + z, a);
            return b.Build(name);
        }

        /// <summary>Check mark standing in the XY plane, facing -Z.</summary>
        public static Mesh CheckMark(string name, float size, float thickness)
        {
            var b = new Builder();
            float s = size;
            var p0 = new Vector3(-0.45f * s, 0.05f * s, 0);
            var p1 = new Vector3(-0.12f * s, -0.3f * s, 0);
            var p2 = new Vector3(0.5f * s, 0.4f * s, 0);
            AddSegment(b, p0, p1, thickness);
            AddSegment(b, p1, p2, thickness);
            return b.Build(name);
        }

        static void AddSegment(Builder b, Vector3 a, Vector3 c, float t)
        {
            var dir = (c - a).normalized;
            var side = new Vector3(-dir.y, dir.x, 0) * t * 0.5f;
            b.Quad(a - side, a + side, c + side, c - side);
        }

        /// <summary>
        /// Square track of modular tiles (two alternating materials) around the 5 m centreline, half-width hw, tile size ts.
        /// Tile tops at y=0. Submesh 0 light tiles, submesh 1 dark tiles.
        /// </summary>
        public static Mesh TrackTiles(string name, float side, float halfWidth, float tile, float gap, float thickness)
        {
            var b = new Builder();
            float min = -halfWidth, max = side + halfWidth;
            int count = Mathf.RoundToInt((max - min) / tile);
            float innerMin = halfWidth, innerMax = side - halfWidth;
            for (int i = 0; i < count; i++)
                for (int j = 0; j < count; j++)
                {
                    float cx = min + (i + 0.5f) * tile, cz = min + (j + 0.5f) * tile;
                    if (cx > innerMin && cx < innerMax && cz > innerMin && cz < innerMax) continue;
                    b.Box(new Vector3(cx, -thickness * 0.5f, cz), new Vector3(tile - gap, thickness, tile - gap), (i + j) % 2);
                }
            return b.Build(name);
        }

        /// <summary>
        /// Continuous walkway: four flat slabs (no gaps, no tiles) forming the square ring of the lane, top at y = 0.
        /// The ends are mitred by letting the two horizontal sides span the full width and the vertical sides fill between.
        /// </summary>
        public static Mesh Walkway(string name, float side, float halfWidth, float thickness)
        {
            var b = new Builder();
            float full = side + 2f * halfWidth;
            float y = -thickness * 0.5f;
            b.Box(new Vector3(side * 0.5f, y, 0f), new Vector3(full, thickness, 2f * halfWidth));                 // south (side 0)
            b.Box(new Vector3(side * 0.5f, y, side), new Vector3(full, thickness, 2f * halfWidth));               // north (side 2)
            float inner = side - 2f * halfWidth;
            b.Box(new Vector3(0f, y, side * 0.5f), new Vector3(2f * halfWidth, thickness, inner));                // west (side 3)
            b.Box(new Vector3(side, y, side * 0.5f), new Vector3(2f * halfWidth, thickness, inner));              // east (side 1)
            return b.Build(name);
        }

        /// <summary>
        /// Thin painted lines across the lane, one per station (every 'spacing' metres along the perimeter). Corner stations
        /// get a diagonal line from the inner to the outer corner. Lines lie at y = lift, facing up.
        /// </summary>
        public static Mesh StationLines(string name, float side, float halfWidth, float spacing, float width, float lift)
        {
            var b = new Builder();
            float h = width * 0.5f;
            float hw = halfWidth - 0.05f;
            int perSide = Mathf.RoundToInt(side / spacing);
            for (int s = 0; s < 4; s++)
            {
                for (int k = 0; k < perSide; k++)
                {
                    float t = k * spacing;
                    if (k == 0)
                    {
                        // corner: diagonal from the inner corner to the outer corner
                        Vector2 c = s == 0 ? new Vector2(0f, 0f) : s == 1 ? new Vector2(side, 0f) : s == 2 ? new Vector2(side, side) : new Vector2(0f, side);
                        Vector2 inward = new Vector2(side * 0.5f, side * 0.5f) - c;
                        inward = new Vector2(Mathf.Sign(inward.x), Mathf.Sign(inward.y));
                        Vector2 a = c + inward * hw, o = c - inward * hw;
                        Vector2 dir = (a - o).normalized, perp = new Vector2(-dir.y, dir.x) * h;
                        Strip(b, o, a, perp, lift);
                        continue;
                    }
                    Vector2 p0, p1;
                    switch (s)
                    {
                        case 0: p0 = new Vector2(t, -hw); p1 = new Vector2(t, hw); break;
                        case 1: p0 = new Vector2(side - hw, t); p1 = new Vector2(side + hw, t); break;
                        case 2: p0 = new Vector2(side - t, side - hw); p1 = new Vector2(side - t, side + hw); break;
                        default: p0 = new Vector2(-hw, side - t); p1 = new Vector2(hw, side - t); break;
                    }
                    Vector2 d = (p1 - p0).normalized, pp = new Vector2(-d.y, d.x) * h;
                    Strip(b, p0, p1, pp, lift);
                }
            }
            return b.Build(name);
        }

        static void Strip(Builder b, Vector2 p0, Vector2 p1, Vector2 perp, float y)
        {
            var a = new Vector3(p0.x - perp.x, y, p0.y - perp.y);
            var c = new Vector3(p0.x + perp.x, y, p0.y + perp.y);
            var d = new Vector3(p1.x + perp.x, y, p1.y + perp.y);
            var e = new Vector3(p1.x - perp.x, y, p1.y - perp.y);
            // make sure the quad faces up regardless of the strip direction
            if (Vector3.Cross(c - a, d - a).y > 0f) b.Quad(a, c, d, e); else b.Quad(a, e, d, c);   // Tri normal = Cross(b - a, c - a) must point up
        }

        /// <summary>Square outline strip in the XZ plane (centred on a square from min to max), width w, facing up.</summary>
        public static Mesh SquareOutline(string name, float min, float max, float width)
        {
            var b = new Builder();
            float h = width * 0.5f;
            // four bands
            b.Quad(new Vector3(min - h, 0, min - h), new Vector3(min - h, 0, min + h), new Vector3(max + h, 0, min + h), new Vector3(max + h, 0, min - h));
            b.Quad(new Vector3(min - h, 0, max - h), new Vector3(min - h, 0, max + h), new Vector3(max + h, 0, max + h), new Vector3(max + h, 0, max - h));
            b.Quad(new Vector3(min - h, 0, min + h), new Vector3(min - h, 0, max - h), new Vector3(min + h, 0, max - h), new Vector3(min + h, 0, min + h));
            b.Quad(new Vector3(max - h, 0, min + h), new Vector3(max - h, 0, max - h), new Vector3(max + h, 0, max - h), new Vector3(max + h, 0, min + h));
            return b.Build(name);
        }

        /// <summary>Low outer barrier: posts every metre plus a top rail, at offset 'off' outside the 5 m square.</summary>
        public static Mesh Rails(string name, float side, float off, float height)
        {
            var b = new Builder { boxUv = true };   // wood grain runs along posts and rails
            float min = -off, max = side + off;
            float post = 0.08f, rail = 0.06f;
            int n = Mathf.RoundToInt(max - min);
            for (int i = 0; i <= n; i++)
            {
                float p = min + (max - min) * i / n;
                b.Box(new Vector3(p, height * 0.5f, min), new Vector3(post, height, post));
                b.Box(new Vector3(p, height * 0.5f, max), new Vector3(post, height, post));
                if (i > 0 && i < n)
                {
                    b.Box(new Vector3(min, height * 0.5f, p), new Vector3(post, height, post));
                    b.Box(new Vector3(max, height * 0.5f, p), new Vector3(post, height, post));
                }
            }
            float len = max - min + post;
            float mid = (min + max) * 0.5f;
            b.Box(new Vector3(mid, height, min), new Vector3(len, rail, rail));
            b.Box(new Vector3(mid, height, max), new Vector3(len, rail, rail));
            b.Box(new Vector3(min, height, mid), new Vector3(rail, rail, len));
            b.Box(new Vector3(max, height, mid), new Vector3(rail, rail, len));
            return b.Build(name);
        }
    }
}
