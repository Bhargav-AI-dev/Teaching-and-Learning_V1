using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Procedural low-poly meshes saved as Generated/Meshes/&lt;name&gt;.asset: floating islands (grass top + rock
    /// underside, flat shaded), the portal ring, crystals, cone trees, rocks, a unit cube, a sphere and a quad.
    /// Bridge decks use the unit cube scaled by data, so no span length is baked into a mesh.
    /// </summary>
    public static class SkyBridgeMeshFactory
    {
        static readonly Dictionary<string, Mesh> made = new Dictionary<string, Mesh>();

        public static void Begin()
        {
            SkyBridgeEditorPaths.Ensure(SkyBridgeEditorPaths.Meshes);
            made.Clear();
        }

        /// <summary>Writes the mesh to its own asset, updating an existing one in place so scene references survive.</summary>
        static Mesh Save(Mesh mesh)
        {
            if (made.TryGetValue(mesh.name, out var done)) { Object.DestroyImmediate(mesh); return done; }
            string path = SkyBridgeEditorPaths.Meshes + "/" + mesh.name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null)
            {
                old.Clear();
                EditorUtility.CopySerialized(mesh, old);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(old);
                made[old.name] = old;
                return old;
            }
            AssetDatabase.CreateAsset(mesh, path);
            made[mesh.name] = mesh;
            return mesh;
        }

        public static void End() { AssetDatabase.SaveAssets(); }

        // ------------------------------------------------------------------ builders

        sealed class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<int>[] tris = { new List<int>(), new List<int>() };
            public readonly List<Color> c = new List<Color>();

            /// <summary>Flat-shaded triangle (own vertices).</summary>
            public void Tri(int sub, Vector3 a, Vector3 b, Vector3 d)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(d);
                tris[sub].Add(i); tris[sub].Add(i + 1); tris[sub].Add(i + 2);
            }

            public Mesh Build(string name, int subMeshes)
            {
                var m = new Mesh { name = name };
                m.SetVertices(v);
                m.subMeshCount = subMeshes;
                for (int s = 0; s < subMeshes; s++) m.SetTriangles(tris[s], s);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        /// <summary>Grass-topped floating rock. Submesh 0 = grass top, 1 = rock. Top surface at y = 0.</summary>
        public static Mesh Island(string name, float radius, float depth, int seed, float stretchZ = 1f)
        {
            var r = new System.Random(seed);
            float J(float a) => (float)(r.NextDouble() * 2 - 1) * a;
            const int n = 14;
            var rim = new Vector3[n];
            var lip = new Vector3[n];
            var mid = new Vector3[n];
            var low = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float ang = i * Mathf.PI * 2f / n;
                float rr = radius * (1f + J(0.12f));
                var dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang) * stretchZ);
                rim[i] = dir * rr + Vector3.up * J(0.06f);
                lip[i] = dir * rr * 1.02f + Vector3.down * (0.35f + J(0.1f));
                mid[i] = dir * rr * (0.68f + J(0.08f)) + Vector3.down * (depth * 0.42f + J(depth * 0.08f));
                low[i] = dir * rr * (0.3f + J(0.06f)) + Vector3.down * (depth * 0.78f + J(depth * 0.08f));
            }
            var tip = Vector3.down * depth + new Vector3(J(radius * 0.15f), 0f, J(radius * 0.15f));
            var b = new Builder();
            var centre = Vector3.up * 0.04f;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                b.Tri(0, centre, rim[j], rim[i]);
                b.Tri(0, rim[i], rim[j], lip[i]);
                b.Tri(0, rim[j], lip[j], lip[i]);
                b.Tri(1, lip[i], lip[j], mid[i]);
                b.Tri(1, lip[j], mid[j], mid[i]);
                b.Tri(1, mid[i], mid[j], low[i]);
                b.Tri(1, mid[j], low[j], low[i]);
                b.Tri(1, low[i], low[j], tip);
            }
            return Save(b.Build(name, 2));
        }

        public static Mesh Torus(string name, float radius, float tube, int seg = 40, int side = 10)
        {
            var m = new Mesh { name = name };
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var c = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius;
                for (int k = 0; k <= side; k++)
                {
                    float t = k * Mathf.PI * 2f / side;
                    var n = new Vector3(Mathf.Cos(a) * Mathf.Cos(t), Mathf.Sin(a) * Mathf.Cos(t), Mathf.Sin(t));
                    verts.Add(c + n * tube);
                }
            }
            for (int i = 0; i < seg; i++)
                for (int k = 0; k < side; k++)
                {
                    int a0 = i * (side + 1) + k, a1 = a0 + side + 1;
                    tris.AddRange(new[] { a0, a1, a0 + 1, a0 + 1, a1, a1 + 1 });
                }
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return Save(m);
        }

        public static Mesh Disc(string name, float radius, int seg = 40)
        {
            var b = new Builder();
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                b.Tri(0, Vector3.zero, new Vector3(Mathf.Cos(a1), Mathf.Sin(a1)) * radius, new Vector3(Mathf.Cos(a0), Mathf.Sin(a0)) * radius);
            }
            return Save(b.Build(name, 1));
        }

        public static Mesh Crystal(string name)
        {
            var b = new Builder();
            var top = Vector3.up * 1f; var bot = Vector3.down * 0.35f;
            const int n = 6;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                var p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * 0.28f;
                var p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * 0.28f;
                b.Tri(0, top, p1, p0);
                b.Tri(0, bot, p0, p1);
            }
            return Save(b.Build(name, 1));
        }

        /// <summary>Low-poly cone tree: submesh 0 trunk, 1 foliage (two stacked cones). Base at y = 0, ~1 m tall.</summary>
        public static Mesh ConeTree(string name)
        {
            var b = new Builder();
            Cone(b, 0, Vector3.zero, 0.07f, 0.35f, 6);
            Cone(b, 1, new Vector3(0f, 0.25f, 0f), 0.38f, 0.55f, 7);
            Cone(b, 1, new Vector3(0f, 0.55f, 0f), 0.28f, 0.45f, 7);
            return Save(b.Build(name, 2));
        }

        static void Cone(Builder b, int sub, Vector3 baseCentre, float radius, float height, int n)
        {
            var top = baseCentre + Vector3.up * height;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                var p0 = baseCentre + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
                var p1 = baseCentre + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                b.Tri(sub, top, p1, p0);
                b.Tri(sub, baseCentre, p0, p1);
            }
        }

        /// <summary>Low-poly rock (jittered octahedron-ish blob), base near y = 0.</summary>
        public static Mesh Rock(string name, int seed)
        {
            var r = new System.Random(seed);
            float J() => 0.75f + (float)r.NextDouble() * 0.5f;
            var p = new[] { new Vector3(0, 1f * J(), 0), new Vector3(J(), 0.3f, 0), new Vector3(0, 0.3f, J()), new Vector3(-J(), 0.3f, 0), new Vector3(0, 0.3f, -J()), new Vector3(0, -0.2f, 0) };
            var b = new Builder();
            for (int i = 1; i <= 4; i++)
            {
                int j = i == 4 ? 1 : i + 1;
                b.Tri(0, p[0], p[j], p[i]);
                b.Tri(0, p[5], p[i], p[j]);
            }
            return Save(b.Build(name, 1));
        }

        public static Mesh Cube(string name = "SB_UnitCube")
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var m = Object.Instantiate(tmp.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(tmp);
            m.name = name;
            return Save(m);
        }

        public static Mesh Sphere(string name = "SB_Sphere")
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var m = Object.Instantiate(tmp.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(tmp);
            m.name = name;
            return Save(m);
        }

        public static Mesh Cylinder(string name = "SB_Cylinder")
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var m = Object.Instantiate(tmp.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(tmp);
            m.name = name;
            return Save(m);
        }

        public static Mesh Quad(string name = "SB_Quad")
        {
            var m = new Mesh { name = name };
            m.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) });
            m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) });
            m.SetTriangles(new[] { 0, 2, 1, 2, 3, 1 }, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return Save(m);
        }
    }
}
