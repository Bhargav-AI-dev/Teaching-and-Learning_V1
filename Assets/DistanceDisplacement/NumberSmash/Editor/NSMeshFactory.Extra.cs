using System.Collections.Generic;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash.Editor
{
    /// <summary>Extra procedural shapes for the punch / candy-neon update.</summary>
    public static partial class NSMeshFactory
    {
        /// <summary>Appends an existing mesh (flat shaded) transformed by m into the builder.</summary>
        static void AddMesh(Builder b, Mesh mesh, Matrix4x4 m, int submesh)
        {
            var v = mesh.vertices;
            var tris = mesh.triangles;
            for (int i = 0; i < tris.Length; i += 3)
                b.Tri(m.MultiplyPoint3x4(v[tris[i]]), m.MultiplyPoint3x4(v[tris[i + 1]]), m.MultiplyPoint3x4(v[tris[i + 2]]), submesh);
        }

        static Matrix4x4 TRS(Vector3 p, Vector3 euler, Vector3 s) { return Matrix4x4.TRS(p, Quaternion.Euler(euler), s); }

        /// <summary>
        /// Distinctive window frame: a chamfered (octagonal-cornered) bevelled rim in the XY plane, facing -Z, with a diamond crest
        /// on top. Submesh 0 = rim.
        /// </summary>
        public static Mesh ChamferFrame(string name, float w, float h, float chamfer, float border, float depth)
        {
            var b = new Builder();
            float x = w * 0.5f, y = h * 0.5f, c = chamfer;
            // outer octagon outline (clockwise from bottom-left chamfer)
            var outer = new[]
            {
                new Vector2(-x + c, -y), new Vector2(-x, -y + c), new Vector2(-x, y - c), new Vector2(-x + c, y),
                new Vector2(x - c, y), new Vector2(x, y - c), new Vector2(x, -y + c), new Vector2(x - c, -y)
            };
            float ix = x - border, iy = y - border, ic = Mathf.Max(0.01f, c - border * 0.4f);
            var inner = new[]
            {
                new Vector2(-ix + ic, -iy), new Vector2(-ix, -iy + ic), new Vector2(-ix, iy - ic), new Vector2(-ix + ic, iy),
                new Vector2(ix - ic, iy), new Vector2(ix, iy - ic), new Vector2(ix, -iy + ic), new Vector2(ix - ic, -iy)
            };
            float zf = -depth * 0.5f, zb = depth * 0.5f, bevel = depth * 0.35f;
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                Vector3 o0 = new Vector3(outer[i].x, outer[i].y, zf + bevel), o1 = new Vector3(outer[j].x, outer[j].y, zf + bevel);
                Vector3 i0 = new Vector3(inner[i].x, inner[i].y, zf), i1 = new Vector3(inner[j].x, inner[j].y, zf);
                Vector3 ob0 = new Vector3(outer[i].x, outer[i].y, zb), ob1 = new Vector3(outer[j].x, outer[j].y, zb);
                Vector3 ib0 = new Vector3(inner[i].x, inner[i].y, zb), ib1 = new Vector3(inner[j].x, inner[j].y, zb);
                // front (bevelled toward the viewer), back, outer side, inner side; both windings so it reads from both sides
                b.Quad(i0, o0, o1, i1); b.Quad(i1, o1, o0, i0);
                b.Quad(ib1, ob1, ob0, ib0); b.Quad(ib0, ob0, ob1, ib1);
                b.Quad(o0, ob0, ob1, o1); b.Quad(o1, ob1, ob0, o0);
                b.Quad(i1, ib1, ib0, i0); b.Quad(i0, ib0, ib1, i1);
            }
            return b.Build(name);
        }

        /// <summary>Small faceted gem (octahedron), used for frame studs, crests and orbs.</summary>
        public static Mesh Gem(string name, float radius, float height)
        {
            var b = new Builder();
            var top = Vector3.up * height; var bot = Vector3.down * height;
            var ring = new Vector3[6];
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; ring[i] = new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius); }
            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                b.Tri(top, ring[j], ring[i]);
                b.Tri(bot, ring[i], ring[j]);
            }
            return b.Build(name);
        }

        /// <summary>
        /// Low-poly boxing glove / fist gauntlet around the controller tip. Origin = fist centre, knuckles toward +Z (punch
        /// direction). Submesh 0 = glove (hand colour), submesh 1 = cuff and knuckle band (white).
        /// </summary>
        public static Mesh Glove(string name)
        {
            var b = new Builder();
            var blob = Blob("tmp_glove_blob", 0.5f, 0.06f, 5, 1);
            var cuff = Frustum("tmp_cuff", 0.5f, 0.5f, 1f, 10);
            // main fist
            AddMesh(b, blob, TRS(new Vector3(0f, 0f, 0.01f), Vector3.zero, new Vector3(0.15f, 0.13f, 0.17f)), 0);
            // thumb along the side
            AddMesh(b, blob, TRS(new Vector3(-0.07f, -0.015f, -0.005f), new Vector3(0f, 0f, 20f), new Vector3(0.055f, 0.07f, 0.11f)), 0);
            // knuckle band (bright) across the punching face
            AddMesh(b, blob, TRS(new Vector3(0f, 0.012f, 0.075f), Vector3.zero, new Vector3(0.135f, 0.07f, 0.045f)), 1);
            // cuff behind the fist (frustum built along +Y: rotate so it runs along -Z)
            AddMesh(b, cuff, TRS(new Vector3(0f, 0f, -0.06f), new Vector3(-90f, 0f, 0f), new Vector3(0.13f, 0.07f, 0.12f)), 1);
            Object.DestroyImmediate(blob);
            Object.DestroyImmediate(cuff);
            return b.Build(name);
        }

        /// <summary>Vertical strip (XY plane, facing -Z) with proper UVs (v = 1 at the top), pivot at the top centre.</summary>
        public static Mesh UvStrip(string name, float width, float height, int rows)
        {
            var m = new Mesh { name = name };
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int r = 0; r <= rows; r++)
            {
                float k = (float)r / rows;
                float wk = width * (1f + 0.35f * k);   // widens as it falls
                v.Add(new Vector3(-wk * 0.5f, -height * k, 0f)); uv.Add(new Vector2(0f, 1f - k)); n.Add(Vector3.back);
                v.Add(new Vector3(wk * 0.5f, -height * k, 0f)); uv.Add(new Vector2(1f, 1f - k)); n.Add(Vector3.back);
            }
            for (int r = 0; r < rows; r++)
            {
                int a = r * 2;
                // clockwise seen from -Z: top-left, top-right, bottom-right / top-left, bottom-right, bottom-left
                t.Add(a); t.Add(a + 1); t.Add(a + 3);
                t.Add(a); t.Add(a + 3); t.Add(a + 2);
            }
            m.SetVertices(v); m.SetUVs(0, uv); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Arc band in the XY plane (rainbow), facing -Z, with u along the arc and v across the band.</summary>
        public static Mesh ArcBand(string name, float radius, float width, float startDeg, float endDeg, int segments)
        {
            var m = new Mesh { name = name };
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float k = (float)i / segments;
                float a = Mathf.Deg2Rad * Mathf.Lerp(startDeg, endDeg, k);
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v.Add(d * (radius - width * 0.5f)); uv.Add(new Vector2(k, 0f)); n.Add(Vector3.back);
                v.Add(d * (radius + width * 0.5f)); uv.Add(new Vector2(k, 1f)); n.Add(Vector3.back);
            }
            for (int i = 0; i < segments; i++)
            {
                int a = i * 2;
                t.Add(a); t.Add(a + 1); t.Add(a + 3);
                t.Add(a); t.Add(a + 3); t.Add(a + 2);
            }
            m.SetVertices(v); m.SetUVs(0, uv); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Flat flower head (petals + centre) in the XZ plane facing up. Submesh 0 petals, 1 centre.</summary>
        public static Mesh Flower(string name, int petals, float radius)
        {
            var b = new Builder();
            for (int i = 0; i < petals; i++)
            {
                float a = i * Mathf.PI * 2f / petals;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var side = new Vector3(-dir.z, 0f, dir.x) * radius * 0.28f;
                var tip = dir * radius;
                var mid = dir * radius * 0.45f;
                b.Tri(Vector3.zero, tip, mid - side, 0);
                b.Tri(Vector3.zero, mid + side, tip, 0);
            }
            for (int i = 0; i < 8; i++)
            {
                float a0 = i * Mathf.PI / 4f, a1 = (i + 1) * Mathf.PI / 4f;
                var up = Vector3.up * 0.01f;
                b.Tri(up, new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * radius * 0.22f + up, new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * radius * 0.22f + up, 1);
            }
            return b.Build(name);
        }

        /// <summary>
        /// Glowing trim strips along the inner and outer edges of each side of the square lane. Submesh k = side k
        /// (0 south, 1 east, 2 north, 3 west) so every side can have its own accent material.
        /// </summary>
        public static Mesh SideTrims(string name, float side, float halfWidth, float stripWidth, float height)
        {
            var b = new Builder();
            float o = halfWidth, w = stripWidth, h = height;
            float len = side + 2f * o;
            // south (z = 0): outer z = -o, inner z = +o
            b.Box(new Vector3(side * 0.5f, h * 0.5f, -o), new Vector3(len, h, w), 0);
            b.Box(new Vector3(side * 0.5f, h * 0.5f, o), new Vector3(side - 2f * o, h, w), 0);
            // east (x = side)
            b.Box(new Vector3(side + o, h * 0.5f, side * 0.5f), new Vector3(w, h, len), 1);
            b.Box(new Vector3(side - o, h * 0.5f, side * 0.5f), new Vector3(w, h, side - 2f * o), 1);
            // north (z = side)
            b.Box(new Vector3(side * 0.5f, h * 0.5f, side + o), new Vector3(len, h, w), 2);
            b.Box(new Vector3(side * 0.5f, h * 0.5f, side - o), new Vector3(side - 2f * o, h, w), 2);
            // west (x = 0)
            b.Box(new Vector3(-o, h * 0.5f, side * 0.5f), new Vector3(w, h, len), 3);
            b.Box(new Vector3(o, h * 0.5f, side * 0.5f), new Vector3(w, h, side - 2f * o), 3);
            return b.Build(name);
        }

        /// <summary>Mushroom: stem (submesh 0) and a domed cap (submesh 1).</summary>
        public static Mesh Mushroom(string name)
        {
            var b = new Builder();
            var stem = Frustum("tmp_stem", 0.07f, 0.05f, 0.28f, 8);
            var cap = Blob("tmp_cap", 0.5f, 0.04f, 9, 1);
            AddMesh(b, stem, Matrix4x4.identity, 0);
            AddMesh(b, cap, TRS(new Vector3(0f, 0.3f, 0f), Vector3.zero, new Vector3(0.34f, 0.17f, 0.34f)), 1);
            Object.DestroyImmediate(stem);
            Object.DestroyImmediate(cap);
            return b.Build(name);
        }
    }
}
