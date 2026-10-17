using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DistanceDisplacement.Editor
{
    /// <summary>Procedural meshes, decimation (LODs) and mesh combining for the Distance And Displacement scene.</summary>
    public static class DDMeshTools
    {
        // ------------------------------------------------------------------ basic builders
        public static Mesh Make(string name, List<Vector3> v, List<int> t, List<Vector2> uv = null, List<Color> colors = null, bool flat = true)
        {
            if (colors != null && uv == null) uv = colors.Select(DDPalette.UV).ToList();
            var mesh = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            if (flat)
            {
                var fv = new List<Vector3>(t.Count); var fuv = uv != null ? new List<Vector2>(t.Count) : null; var fc = colors != null ? new List<Color>(t.Count) : null;
                for (int i = 0; i < t.Count; i++) { fv.Add(v[t[i]]); fuv?.Add(uv[t[i]]); fc?.Add(colors[t[i]]); }
                mesh.indexFormat = fv.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(fv);
                if (fuv != null) mesh.SetUVs(0, fuv);
                if (fc != null) mesh.SetColors(fc);
                mesh.SetTriangles(Enumerable.Range(0, fv.Count).ToList(), 0);
            }
            else
            {
                mesh.SetVertices(v);
                if (uv != null) mesh.SetUVs(0, uv);
                if (colors != null) mesh.SetColors(colors);
                mesh.SetTriangles(t, 0);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Flat strip along a ground polyline with mitred joins. u runs across (0..1), v = metres / vScale.</summary>
        public static Mesh Ribbon(string name, IList<Vector3> pts, float width, float y, float vScale = 1f, float edgeDrop = 0f, Func<int, float> heightAt = null)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            float arc = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0) arc += DDPath.Flat(pts[i] - pts[i - 1]).magnitude;
                var a = i > 0 ? DDPath.Flat(pts[i] - pts[i - 1]).normalized : DDPath.Flat(pts[1] - pts[0]).normalized;
                var b = i < pts.Count - 1 ? DDPath.Flat(pts[i + 1] - pts[i]).normalized : a;
                var na = new Vector3(-a.z, 0f, a.x); var nb = new Vector3(-b.z, 0f, b.x);
                var n = (na + nb); if (n.sqrMagnitude < 1e-6f) n = na; n.Normalize();
                float miter = 1f / Mathf.Max(0.35f, Vector3.Dot(n, na));
                var p = new Vector3(pts[i].x, heightAt != null ? heightAt(i) : y, pts[i].z);
                v.Add(p + n * width * 0.5f * miter + Vector3.down * edgeDrop); uv.Add(new Vector2(0f, arc / vScale));
                v.Add(p - n * width * 0.5f * miter + Vector3.down * edgeDrop); uv.Add(new Vector2(1f, arc / vScale));
                if (i > 0)
                {
                    int k = v.Count - 4;
                    t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
                }
            }
            var mesh = Make(name, v, t, uv, null, false);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, v.Count).ToList());
            return mesh;
        }

        /// <summary>Rounded rectangle in the XY plane (panel faces -Z toward a viewer looking along +Z).</summary>
        public static Mesh RoundedRect(string name, float w, float h, float r, int seg = 6)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) * 0.5f);
            var outline = new List<Vector3>();
            var corners = new[] { new Vector2(w / 2 - r, h / 2 - r), new Vector2(-w / 2 + r, h / 2 - r), new Vector2(-w / 2 + r, -h / 2 + r), new Vector2(w / 2 - r, -h / 2 + r) };
            for (int c = 0; c < 4; c++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = (c * 90f + i * 90f / seg) * Mathf.Deg2Rad;
                    outline.Add(new Vector3(corners[c].x + Mathf.Cos(a) * r, corners[c].y + Mathf.Sin(a) * r, 0f));
                }
            var v = new List<Vector3> { Vector3.zero }; v.AddRange(outline);
            var uv = v.Select(p => new Vector2(p.x / w + 0.5f, p.y / h + 0.5f)).ToList();
            var t = new List<int>();
            for (int i = 0; i < outline.Count; i++) t.AddRange(new[] { 0, 1 + (i + 1) % outline.Count, 1 + i });
            var mesh = Make(name, v, t, uv, null, false);
            mesh.SetNormals(Enumerable.Repeat(Vector3.back, v.Count).ToList());
            return mesh;
        }

        public static Mesh Quad(string name, float w, float h)
        {
            var v = new List<Vector3> { new Vector3(-w / 2, -h / 2), new Vector3(w / 2, -h / 2), new Vector3(w / 2, h / 2), new Vector3(-w / 2, h / 2) };
            var uv = new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            var mesh = Make(name, v, new List<int> { 0, 2, 1, 0, 3, 2 }, uv, null, false);
            mesh.SetNormals(Enumerable.Repeat(Vector3.back, 4).ToList());
            return mesh;
        }

        public static Mesh Disc(string name, float radius, int seg, bool horizontal)
        {
            var v = new List<Vector3> { Vector3.zero }; var t = new List<int>();
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                v.Add(horizontal ? new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius) : new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
                t.AddRange(new[] { 0, 1 + (i + 1) % seg, 1 + i });
            }
            return Make(name, v, t, null, null, false);
        }

        public static Mesh Star(string name, float outer, float inner, float depth)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            v.Add(new Vector3(0f, 0f, -depth));
            for (int i = 0; i < 10; i++)
            {
                float a = (90f + i * 36f) * Mathf.Deg2Rad; float r = i % 2 == 0 ? outer : inner;
                v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }
            for (int i = 0; i < 10; i++) t.AddRange(new[] { 0, 1 + (i + 1) % 10, 1 + i });
            return Make(name, v, t, null, null, true);
        }

        /// <summary>Prism arrow board (for the signpost): 2D outline extruded by 'depth' along Z.</summary>
        public static Mesh Extrude(string name, IList<Vector2> outline, float depth)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            int n = outline.Count;
            var c = Vector2.zero; foreach (var p in outline) c += p; c /= n;
            v.Add(new Vector3(c.x, c.y, -depth / 2)); foreach (var p in outline) v.Add(new Vector3(p.x, p.y, -depth / 2));
            v.Add(new Vector3(c.x, c.y, depth / 2)); foreach (var p in outline) v.Add(new Vector3(p.x, p.y, depth / 2));
            for (int i = 0; i < n; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % n;
                t.AddRange(new[] { 0, b, a });
                t.AddRange(new[] { n + 1, n + 1 + a, n + 1 + b });
                t.AddRange(new[] { a, b, n + 1 + b, a, n + 1 + b, n + 1 + a });
            }
            return Make(name, v, t, null, null, true);
        }

        /// <summary>Low-poly lumpy boulder (flat shaded).</summary>
        public static Mesh Boulder(string name, int seed, float flatten = 0.7f)
        {
            var rng = new System.Random(seed);
            var v = new List<Vector3>(); var t = new List<int>();
            int rings = 5, seg = 8;
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int s = 0; s < seg; s++)
                {
                    float th = Mathf.PI * 2f * s / seg + (r % 2) * 0.35f;
                    float k = (r == 0 || r == rings) ? 1f : 0.8f + (float)rng.NextDouble() * 0.4f;
                    v.Add(new Vector3(Mathf.Sin(phi) * Mathf.Cos(th) * k, Mathf.Cos(phi) * k * flatten, Mathf.Sin(phi) * Mathf.Sin(th) * k));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    int a = r * seg + s, b = r * seg + (s + 1) % seg, c = (r + 1) * seg + s, d = (r + 1) * seg + (s + 1) % seg;
                    t.AddRange(new[] { a, b, c, b, d, c });
                }
            var mesh = Make(name, v, t, null, null, true);
            return mesh;
        }

        /// <summary>Three stacked cones (low-poly pine) + trunk, coloured by vertex colour.</summary>
        public static Mesh Pine(string name, int seed)
        {
            var rng = new System.Random(seed);
            var v = new List<Vector3>(); var t = new List<int>(); var col = new List<Color>();
            void Cone(float y0, float r, float h, Color c, int seg)
            {
                int start = v.Count; float rot = (float)rng.NextDouble() * 6f;
                for (int i = 0; i < seg; i++) { float a = rot + i * Mathf.PI * 2f / seg; v.Add(new Vector3(Mathf.Cos(a) * r, y0, Mathf.Sin(a) * r)); col.Add(c); }
                v.Add(new Vector3(0f, y0 + h, 0f)); col.Add(c); int tip = v.Count - 1;
                v.Add(new Vector3(0f, y0, 0f)); col.Add(c * 0.7f); int bottom = v.Count - 1;
                for (int i = 0; i < seg; i++) { t.AddRange(new[] { start + i, tip, start + (i + 1) % seg }); t.AddRange(new[] { start + i, start + (i + 1) % seg, bottom }); }
            }
            var trunk = new Color(0.42f, 0.27f, 0.14f);
            Cone(0f, 0.22f, 1.3f, trunk, 5);
            var g1 = new Color(0.16f, 0.45f, 0.21f); var g2 = new Color(0.2f, 0.53f, 0.26f); var g3 = new Color(0.25f, 0.6f, 0.3f);
            Cone(0.9f, 1.55f, 2.3f, g1, 7);
            Cone(2.3f, 1.15f, 2.0f, g2, 7);
            Cone(3.55f, 0.75f, 1.8f, g3, 6);
            return Make(name, v, t, null, col, true);
        }

        // ------------------------------------------------------------------ decimation
        /// <summary>
        /// Reduces a mesh to about 'ratio' of its triangles. First tries Unity's Mesh LOD generator (meshoptimizer),
        /// then falls back to UV-aware vertex clustering.
        /// </summary>
        public static Mesh Simplify(Mesh src, float ratio, string name, out string method)
        {
            int target = Mathf.Max(12, Mathf.RoundToInt(TriangleCount(src) * ratio));
            var viaLod = TryMeshLod(src, target, name);
            if (viaLod != null) { method = "MeshLod"; return viaLod; }
            method = "clustering";
            return ClusterToTarget(src, target, name);
        }

        public static int TriangleCount(Mesh m)
        {
            long n = 0;
            for (int s = 0; s < m.subMeshCount; s++) n += m.GetIndexCount(s) / 3;
            return (int)n;
        }

        static Mesh TryMeshLod(Mesh src, int target, string name)
        {
            try
            {
                var utility = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.MeshLodUtility");
                if (utility == null) return null;
                var copy = UnityEngine.Object.Instantiate(src);
                bool generated = false;
                foreach (var m in utility.GetMethods(BindingFlags.Public | BindingFlags.Static).Where(m => m.Name == "GenerateMeshLods"))
                {
                    var ps = m.GetParameters();
                    var args = new object[ps.Length];
                    args[0] = copy;
                    for (int i = 1; i < ps.Length; i++)
                        args[i] = ps[i].ParameterType == typeof(int) ? (object)12 : ps[i].HasDefaultValue ? ps[i].DefaultValue : Activator.CreateInstance(ps[i].ParameterType);
                    m.Invoke(null, args);
                    generated = true;
                    break;
                }
                var lodCountProp = typeof(Mesh).GetProperty("lodCount");
                var getLod = typeof(Mesh).GetMethod("GetLod", new[] { typeof(int), typeof(int) });
                if (!generated || lodCountProp == null || getLod == null) { UnityEngine.Object.DestroyImmediate(copy); return null; }
                int lodCount = (int)lodCountProp.GetValue(copy);
                if (lodCount <= 1) { UnityEngine.Object.DestroyImmediate(copy); return null; }

                using (var data = Mesh.AcquireReadOnlyMeshData(copy))
                {
                    var md = data[0];
                    var all = new List<int>();
                    bool wide = md.indexFormat == IndexFormat.UInt32;
                    var i32 = wide ? md.GetIndexData<uint>() : default;
                    var i16 = wide ? default : md.GetIndexData<ushort>();
                    var perSub = new List<List<int>>();
                    // Pick, for every submesh, the first level at or under the target share.
                    int bestLevel = lodCount - 1;
                    for (int level = 0; level < lodCount; level++)
                    {
                        long tris = 0;
                        for (int s = 0; s < copy.subMeshCount; s++) tris += IndexCountOf(getLod.Invoke(copy, new object[] { s, level })) / 3;
                        if (tris <= target * 1.05f) { bestLevel = level; break; }
                    }
                    for (int s = 0; s < copy.subMeshCount; s++)
                    {
                        var range = getLod.Invoke(copy, new object[] { s, bestLevel });
                        int start = IndexStartOf(range), count = IndexCountOf(range);
                        int baseVertex = copy.GetSubMesh(s).baseVertex;
                        var list = new List<int>(count);
                        for (int k = 0; k < count; k++) list.Add((int)(wide ? i32[start + k] : i16[start + k]) + baseVertex);
                        perSub.Add(list);
                    }
                    var result = Compact(copy, perSub, name);
                    UnityEngine.Object.DestroyImmediate(copy);
                    return TriangleCount(result) > 0 ? result : null;
                }
            }
            catch (Exception e)
            {
                Debug.Log("[DD] Mesh LOD simplification unavailable (" + e.GetType().Name + ": " + e.Message + "); using clustering.");
                return null;
            }
        }

        static int IndexStartOf(object range) => Convert.ToInt32(Member(range, "indexStart"));
        static int IndexCountOf(object range) => Convert.ToInt32(Member(range, "indexCount"));
        static object Member(object o, string name)
        {
            var t = o.GetType();
            var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null) return p.GetValue(o);
            var f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) ?? t.GetField("m_" + char.ToUpper(name[0]) + name.Substring(1), BindingFlags.NonPublic | BindingFlags.Instance);
            return f.GetValue(o);
        }

        /// <summary>New mesh from per-submesh index lists, keeping only used vertices.</summary>
        static Mesh Compact(Mesh src, List<List<int>> perSub, string name)
        {
            var pos = src.vertices; var nor = src.normals; var uv = src.uv; var col = src.colors;
            var map = new Dictionary<int, int>();
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color>();
            var subs = new List<List<int>>();
            foreach (var list in perSub)
            {
                var outList = new List<int>(list.Count);
                foreach (int i in list)
                {
                    if (!map.TryGetValue(i, out int j))
                    {
                        j = v.Count; map[i] = j; v.Add(pos[i]);
                        if (nor.Length == pos.Length) n.Add(nor[i]);
                        if (uv.Length == pos.Length) u.Add(uv[i]);
                        if (col.Length == pos.Length) c.Add(col[i]);
                    }
                    outList.Add(j);
                }
                subs.Add(outList);
            }
            var mesh = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(v);
            if (n.Count == v.Count) mesh.SetNormals(n);
            if (u.Count == v.Count) mesh.SetUVs(0, u);
            if (c.Count == v.Count) mesh.SetColors(c);
            mesh.subMeshCount = subs.Count;
            for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s, false);
            if (n.Count != v.Count) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh ClusterToTarget(Mesh src, int target, string name)
        {
            var b = src.bounds; float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float lo = size / 4000f, hi = size / 4f; Mesh best = null;
            for (int it = 0; it < 14; it++)
            {
                float cell = Mathf.Sqrt(lo * hi);
                var m = Cluster(src, cell, name);
                int tris = TriangleCount(m);
                if (tris > target) { lo = cell; UnityEngine.Object.DestroyImmediate(m); }
                else { if (best != null) UnityEngine.Object.DestroyImmediate(best); best = m; hi = cell; }
                if (best != null && TriangleCount(best) > target * 0.85f) break;
            }
            return best ?? Cluster(src, hi, name);
        }

        /// <summary>Vertex clustering on a grid of 'cell' metres; vertices only merge when their UVs are also close.</summary>
        public static Mesh Cluster(Mesh src, float cell, string name)
        {
            var pos = src.vertices; var uv = src.uv; var col = src.colors;
            bool hasUv = uv.Length == pos.Length, hasCol = col.Length == pos.Length;
            var key = new Dictionary<(int, int, int, int, int), int>();
            var remap = new int[pos.Length];
            var sumP = new List<Vector3>(); var sumU = new List<Vector2>(); var sumC = new List<Color>(); var cnt = new List<int>();
            for (int i = 0; i < pos.Length; i++)
            {
                var p = pos[i];
                var k = (Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.y / cell), Mathf.FloorToInt(p.z / cell),
                    hasUv ? Mathf.FloorToInt(uv[i].x * 48f) : 0, hasUv ? Mathf.FloorToInt(uv[i].y * 48f) : 0);
                if (!key.TryGetValue(k, out int j))
                {
                    j = sumP.Count; key[k] = j; sumP.Add(Vector3.zero); sumU.Add(Vector2.zero); sumC.Add(Color.clear); cnt.Add(0);
                }
                remap[i] = j; sumP[j] += p; if (hasUv) sumU[j] += uv[i]; if (hasCol) sumC[j] += col[i]; cnt[j]++;
            }
            var v = new List<Vector3>(sumP.Count); var u = new List<Vector2>(); var c = new List<Color>();
            for (int j = 0; j < sumP.Count; j++) { v.Add(sumP[j] / cnt[j]); if (hasUv) u.Add(sumU[j] / cnt[j]); if (hasCol) c.Add(sumC[j] / cnt[j]); }
            var mesh = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(v); if (hasUv) mesh.SetUVs(0, u); if (hasCol) mesh.SetColors(c);
            mesh.subMeshCount = src.subMeshCount;
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var tri = src.GetTriangles(s); var outT = new List<int>(tri.Length / 4);
                var seen = new HashSet<(int, int, int)>();
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    int a = remap[tri[i]], b = remap[tri[i + 1]], d = remap[tri[i + 2]];
                    if (a == b || b == d || a == d) continue;
                    var sorted = Sort3(a, b, d);
                    if (!seen.Add(sorted)) continue;
                    outT.Add(a); outT.Add(b); outT.Add(d);
                }
                mesh.SetTriangles(outT, s, false);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static (int, int, int) Sort3(int a, int b, int c)
        {
            if (a > b) (a, b) = (b, a); if (b > c) (b, c) = (c, b); if (a > b) (a, b) = (b, a);
            return (a, b, c);
        }

        // ------------------------------------------------------------------ combining
        public sealed class Batch
        {
            public readonly Dictionary<Material, List<CombineInstance>> parts = new Dictionary<Material, List<CombineInstance>>();
            public void Add(Mesh mesh, int submesh, Matrix4x4 matrix, Material material)
            {
                if (mesh == null || material == null) return;
                if (!parts.TryGetValue(material, out var list)) parts[material] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, subMeshIndex = submesh, transform = matrix });
            }

            public void AddObject(GameObject go, Matrix4x4 parentToRoot)
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mr = mf.GetComponent<MeshRenderer>(); if (mr == null || mf.sharedMesh == null) continue;
                    var local = go.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                        Add(mf.sharedMesh, s, parentToRoot * local, mr.sharedMaterials[Mathf.Min(s, mr.sharedMaterials.Length - 1)]);
                }
            }

            /// <summary>One mesh per batch with one submesh per material (static scenery: few draw calls).</summary>
            public GameObject Build(string name, Transform parent, string assetPath, bool castShadows = true)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                if (parts.Count == 0) return go;
                var subMeshes = new List<Mesh>(); var mats = new List<Material>();
                foreach (var kv in parts)
                {
                    var m = new Mesh { indexFormat = IndexFormat.UInt32 };
                    m.CombineMeshes(kv.Value.ToArray(), true, true);
                    subMeshes.Add(m); mats.Add(kv.Key);
                }
                var final = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                final.CombineMeshes(subMeshes.Select(m => new CombineInstance { mesh = m, transform = Matrix4x4.identity }).ToArray(), false, false);
                foreach (var m in subMeshes) UnityEngine.Object.DestroyImmediate(m);
                if (final.vertexCount < 65000) final.indexFormat = IndexFormat.UInt16;
                final.RecalculateBounds();
                final = DDSceneBuilder.SaveMesh(final, assetPath);
                go.AddComponent<MeshFilter>().sharedMesh = final;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = mats.ToArray();
                r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                return go;
            }
        }
    }

    /// <summary>Accumulates flat-shaded palette-coloured primitives into one mesh.</summary>
    public sealed class DDMeshBuilder
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<int> t = new List<int>();
        public readonly List<Color> c = new List<Color>();
        public int Triangles => t.Count / 3;

        public void Tri(Vector3 a, Vector3 b, Vector3 d, Color col)
        {
            int k = v.Count; v.Add(a); v.Add(b); v.Add(d); c.Add(col); c.Add(col); c.Add(col); t.Add(k); t.Add(k + 1); t.Add(k + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col) { Tri(a, b, d, col); Tri(a, d, e, col); }

        /// <summary>Box from centre, size and rotation.</summary>
        public void Box(Vector3 center, Vector3 size, Quaternion rot, Color col, bool bottom = false)
        {
            var h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + rot * new Vector3(x * h.x, y * h.y, z * h.z);
            var p000 = P(-1, -1, -1); var p100 = P(1, -1, -1); var p110 = P(1, 1, -1); var p010 = P(-1, 1, -1);
            var p001 = P(-1, -1, 1); var p101 = P(1, -1, 1); var p111 = P(1, 1, 1); var p011 = P(-1, 1, 1);
            Quad(p000, p010, p110, p100, col);       // -Z
            Quad(p101, p111, p011, p001, col);       // +Z
            Quad(p001, p011, p010, p000, col);       // -X
            Quad(p100, p110, p111, p101, col);       // +X
            Quad(p010, p011, p111, p110, col * 1.04f); // top
            if (bottom) Quad(p000, p100, p101, p001, col * 0.8f);
        }

        /// <summary>Cone (or truncated cone when topRadius > 0) standing on 'baseCenter'.</summary>
        public void Cone(Vector3 baseCenter, float radius, float height, int seg, Color col, float rot = 0f, float topRadius = 0f, bool bottom = false)
        {
            var top = baseCenter + Vector3.up * height;
            for (int i = 0; i < seg; i++)
            {
                float a0 = rot + i * Mathf.PI * 2f / seg, a1 = rot + (i + 1) * Mathf.PI * 2f / seg;
                var b0 = baseCenter + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
                var b1 = baseCenter + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                if (topRadius <= 0f) Tri(b0, top, b1, col);
                else
                {
                    var t0 = top + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * topRadius;
                    var t1 = top + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * topRadius;
                    Quad(b0, t0, t1, b1, col);
                    Tri(t0, top, t1, col * 1.03f);
                }
                if (bottom) Tri(b0, b1, baseCenter, col * 0.7f);
            }
        }

        public void AddMesh(Mesh mesh, Matrix4x4 m, Color col)
        {
            var mv = mesh.vertices; var mt = mesh.triangles;
            for (int i = 0; i + 2 < mt.Length; i += 3) Tri(m.MultiplyPoint3x4(mv[mt[i]]), m.MultiplyPoint3x4(mv[mt[i + 1]]), m.MultiplyPoint3x4(mv[mt[i + 2]]), col);
        }

        public Mesh Build(string name) => DDMeshTools.Make(name, v, t, null, c, false);
    }
}


