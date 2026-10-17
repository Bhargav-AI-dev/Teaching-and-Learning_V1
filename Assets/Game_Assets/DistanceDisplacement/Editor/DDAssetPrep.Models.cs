using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DistanceDisplacement.Editor
{
    public static partial class DDAssetPrep
    {
        /// <summary>All primitives of a GLB in Unity space; triangle winding reversed for the handedness change.</summary>
        sealed class Soup
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> t = new List<int>();
            public Bounds Bounds() { var b = new Bounds(v[0], Vector3.zero); foreach (var p in v) b.Encapsulate(p); return b; }
        }

        static Soup Read(DDGlbImporter.Document doc, Func<DDGlbImporter.Primitive, bool> include, Func<Vector3, Vector3> map, bool flipV = true)
        {
            var s = new Soup();
            foreach (var p in doc.primitives.Where(include))
            {
                int b = s.v.Count;
                var nm = p.world.inverse.transpose;
                for (int i = 0; i < p.positions.Length; i++)
                {
                    s.v.Add(map(p.world.MultiplyPoint3x4(p.positions[i])));
                    var nn = p.normals != null ? map(nm.MultiplyVector(p.normals[i])) - map(Vector3.zero) : Vector3.up;
                    s.n.Add(nn.normalized);
                    s.uv.Add(p.uvs != null ? (flipV ? new Vector2(p.uvs[i].x, 1f - p.uvs[i].y) : p.uvs[i]) : Vector2.zero);
                }
                for (int i = 0; i + 2 < p.indices.Length; i += 3) { s.t.Add(b + p.indices[i]); s.t.Add(b + p.indices[i + 2]); s.t.Add(b + p.indices[i + 1]); }
            }
            return s;
        }

        static Vector3 MirrorX(Vector3 g) => new Vector3(-g.x, g.y, g.z);

        static Mesh ToMesh(string name, Soup s)
        {
            var m = new Mesh { name = name, indexFormat = s.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(s.v); m.SetNormals(s.n); m.SetUVs(0, s.uv); m.SetTriangles(s.t, 0); m.RecalculateBounds();
            return m;
        }

        /// <summary>Saves LOD0 / LOD1 (40 % of LOD0) / LOD2 (10 %) meshes and a prefab with a LODGroup.</summary>
        static GameObject LodPrefab(string name, string meshFolder, string prefabPath, Mesh full, float lod0Ratio, Material[] materials, float[] screen, Action<GameObject> extra = null, bool recalcNormals = false)
        {
            Directory.CreateDirectory(meshFolder);
            string m0 = "copy", m1, m2;
            var lod0 = lod0Ratio >= 0.999f ? UnityEngine.Object.Instantiate(full) : DDMeshTools.Simplify(full, lod0Ratio, name + "_LOD0", out m0);
            var lod1 = DDMeshTools.Simplify(lod0, 0.4f, name + "_LOD1", out m1);
            var lod2 = DDMeshTools.Simplify(lod0, 0.1f, name + "_LOD2", out m2);
            if (recalcNormals) { lod1.RecalculateNormals(); lod2.RecalculateNormals(); }
            foreach (var m in new[] { lod0, lod1, lod2 })
            {
                m.RecalculateBounds();
                if (m.uv.Length == m.vertexCount && m.normals.Length == m.vertexCount) m.RecalculateTangents();
            }
            lod0 = DDSceneBuilder.SaveMesh(lod0, meshFolder + "/" + name + "_LOD0.asset");
            lod1 = DDSceneBuilder.SaveMesh(lod1, meshFolder + "/" + name + "_LOD1.asset");
            lod2 = DDSceneBuilder.SaveMesh(lod2, meshFolder + "/" + name + "_LOD2.asset");
            Note(name + ": source " + DDMeshTools.TriangleCount(full) + " tris -> LOD0 " + DDMeshTools.TriangleCount(lod0) + " (" + m0 + "), LOD1 " + DDMeshTools.TriangleCount(lod1) + " (" + m1 + "), LOD2 " + DDMeshTools.TriangleCount(lod2));
            var root = new GameObject(name);
            var lods = new List<LOD>();
            var meshes = new[] { lod0, lod1, lod2 };
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject(name + "_LOD" + i);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = materials.Take(Mathf.Max(1, meshes[i].subMeshCount)).ToArray();
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                lods.Add(new LOD(screen[i], new Renderer[] { r }));
            }
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(lods.ToArray());
            group.RecalculateBounds();
            extra?.Invoke(root);
            Directory.CreateDirectory(Path.GetDirectoryName(prefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        // ---- cabin (low_poly_home_1.glb): red roof, wooden walls, lit windows
        static void BuildCabin()
        {
            var doc = DDGlbImporter.Load(Src + "/low_poly_home_1.glb");
            var s = Read(doc, p => true, MirrorX, false);
            var slots = new[] { "Trim", "WallLight", "Dark", "Window", "Base", "RoofRed", "RoofRedDark", "Wall", "Chimney", "RoofFlat" };
            var tris = Enumerable.Range(0, slots.Length).Select(_ => new List<int>()).ToArray();
            for (int i = 0; i + 2 < s.t.Count; i += 3)
            {
                var uv = (s.uv[s.t[i]] + s.uv[s.t[i + 1]] + s.uv[s.t[i + 2]]) / 3f;
                int cell = Mathf.Clamp((int)(Mathf.Repeat(uv.x, 1f) * 3f), 0, 2) + 3 * Mathf.Clamp((int)(Mathf.Repeat(uv.y, 1f) * 3f), 0, 2);
                if (cell == 4) continue;    // dark base plate under the model
                var a = s.v[s.t[i]]; var b = s.v[s.t[i + 1]]; var c = s.v[s.t[i + 2]];
                var nrm = Vector3.Cross(b - a, c - a).normalized;
                int slot = cell;
                if (cell == 3 && Mathf.Abs(nrm.y) > 0.5f) slot = 9;   // grey cell on flat faces = porch roof, not glass
                tris[slot].AddRange(new[] { s.t[i], s.t[i + 1], s.t[i + 2] });
            }
            var used = Enumerable.Range(0, slots.Length).Where(i => tris[i].Count > 0).ToList();
            var bounds = s.Bounds();
            var rot = Quaternion.Euler(0f, CabinYaw, 0f);
            var v = new List<Vector3>(); var subs = new List<List<int>>();
            foreach (int slot in used)
            {
                var list = new List<int>();
                foreach (int idx in tris[slot]) { v.Add(rot * (s.v[idx] - bounds.center)); list.Add(v.Count - 1); }
                subs.Add(list);
            }
            var b2 = new Bounds(v[0], Vector3.zero); foreach (var p in v) b2.Encapsulate(p);
            float scale = CabinWidth / b2.size.x;
            // Centred on X, floor at y = 0, FRONT at z = 0 with the body behind it (+Z).
            for (int i = 0; i < v.Count; i++) v[i] = new Vector3((v[i].x - b2.center.x) * scale, (v[i].y - b2.min.y) * scale, (v[i].z - b2.min.z) * scale);
            var mesh = new Mesh { name = "Cabin", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Note("Cabin parts: " + string.Join(", ", used.Select(i => slots[i] + " " + tris[i].Count / 3)) + "; size " + mesh.bounds.size.ToString("F2"));
            var colors = new Dictionary<string, Color>
            {
                { "Trim", new Color(0.93f, 0.9f, 0.82f) }, { "WallLight", new Color(0.78f, 0.53f, 0.3f) }, { "Dark", new Color(0.2f, 0.16f, 0.13f) },
                { "Window", new Color(1f, 0.85f, 0.4f) }, { "RoofRed", new Color(0.82f, 0.26f, 0.21f) }, { "RoofRedDark", new Color(0.7f, 0.2f, 0.17f) },
                { "Wall", new Color(0.66f, 0.41f, 0.23f) }, { "Chimney", new Color(0.45f, 0.24f, 0.18f) }, { "RoofFlat", new Color(0.82f, 0.26f, 0.21f) },
            };
            var mats = used.Select(i =>
            {
                string n = slots[i] == "RoofRed" || slots[i] == "RoofFlat" ? "M_CabinRoofRed" : "M_Cabin" + slots[i];
                return slots[i] == "Window"
                    ? DDSceneBuilder.Mat("Materials/Buildings/" + n, colors[slots[i]], 0.6f, emission: new Color(1f, 0.72f, 0.28f) * 1.6f)
                    : DDSceneBuilder.Mat("Materials/Buildings/" + n, colors[slots[i]], slots[i].StartsWith("Roof") ? 0.25f : 0.12f, doubleSided: true);
            }).ToArray();
            var lamp = DDSceneBuilder.Mat("Materials/Buildings/M_PorchLamp", new Color(1f, 0.9f, 0.6f), 0.5f, emission: new Color(1f, 0.75f, 0.35f) * 2.5f);
            LodPrefab("Cabin", Root + "/Models/Cabin", Root + "/Prefabs/Buildings/DestinationCabin.prefab", mesh, 1f, mats, new[] { 0.2f, 0.06f, 0.008f }, root =>
            {
                foreach (float x in new[] { -0.95f, 0.95f })
                {
                    var l = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    UnityEngine.Object.DestroyImmediate(l.GetComponent<Collider>());
                    l.name = "Porch lamp";
                    l.transform.SetParent(root.transform, false);
                    l.transform.localPosition = new Vector3(CabinDoorX + x, 2.25f, -0.18f);
                    l.transform.localScale = Vector3.one * 0.2f;
                    l.GetComponent<MeshRenderer>().sharedMaterial = lamp;
                    l.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
                void Part(string n, Vector3 c, Vector3 size, Color col, string mat)
                {
                    var pb = new DDMeshBuilder(); pb.Box(c, size, Quaternion.identity, Color.white, true);
                    var pm = DDSceneBuilder.SaveMesh(DDMeshTools.Make(n, pb.v, pb.t, null, null, true), Root + "/Models/Cabin/" + n + ".asset");
                    var pg = new GameObject(n); pg.transform.SetParent(root.transform, false);
                    pg.AddComponent<MeshFilter>().sharedMesh = pm;
                    pg.AddComponent<MeshRenderer>().sharedMaterial = DDSceneBuilder.Mat("Materials/Buildings/" + mat, col, 0.15f);
                }
                Part("CabinDoorFrame", new Vector3(CabinDoorX, 1.12f, -0.04f), new Vector3(1.3f, 2.25f, 0.06f), new Color(0.93f, 0.9f, 0.82f), "M_CabinTrim");
                Part("CabinDoor", new Vector3(CabinDoorX, 1.05f, -0.09f), new Vector3(1.1f, 2.1f, 0.08f), new Color(0.35f, 0.2f, 0.1f), "M_CabinDoor");
                Part("CabinDoorKnob", new Vector3(CabinDoorX + 0.38f, 1.05f, -0.15f), new Vector3(0.08f, 0.08f, 0.05f), new Color(0.9f, 0.75f, 0.3f), "M_CabinKnob");
                Part("CabinStep", new Vector3(CabinDoorX, 0.1f, -0.5f), new Vector3(1.9f, 0.2f, 0.9f), new Color(0.55f, 0.36f, 0.2f), "M_CabinStep");
            }, true);
            UnityEngine.Object.DestroyImmediate(mesh);
            RenderSides(CabinPrefab(), "cabin_sides", 11f);
        }

        // ---- Path B surface (stone_brick_path.glb, straight piece) tiled as 1.9 x 5 m segments
        static void BuildStoneSegment()
        {
            var doc = DDGlbImporter.Load(Src + "/stone_brick_path.glb");
            bool Straight(DDGlbImporter.Primitive p)
            {
                float maxDepth = float.MinValue;
                foreach (var q in p.positions) maxDepth = Mathf.Max(maxDepth, -p.world.MultiplyPoint3x4(q).z);
                return maxDepth < 170f;
            }
            // Tile space: Unity X = glTF Z (width), Y = glTF Y (up), Z = glTF X (length). The swap is the handedness flip.
            var s = Read(doc, Straight, g => new Vector3(g.z, g.y, g.x));
            var b = s.Bounds();
            float scale = 1.9f / b.size.x;
            float stretch = StoneTileLength / (b.size.z * scale);
            const float top = 0.045f;
            for (int i = 0; i < s.v.Count; i++)
            {
                var p = s.v[i] - b.center;
                s.v[i] = new Vector3(p.x * scale, (s.v[i].y - b.max.y) * scale + top, p.z * scale * stretch);
                var nn = s.n[i]; s.n[i] = new Vector3(nn.x, nn.y, nn.z / stretch).normalized;
            }
            var full = ToMesh("StonePath", s);
            Note("Stone path straight piece: " + DDMeshTools.TriangleCount(full) + " tris, " + b.size.ToString("F1") + " source units -> 1.9 x " + StoneTileLength + " m tile (stretch " + stretch.ToString("F3") + ")");
            var baseTex = ExtractImage(doc, 0, Root + "/Models/Path/Textures/StonePath_basecolor.png", false, 1024);
            var normalTex = doc.images.Count > 1 ? ExtractImage(doc, 1, Root + "/Models/Path/Textures/StonePath_normal.png", true, 512) : null;
            var mat = DDSceneBuilder.Mat("Materials/Paths/M_StonePath", new Color(1f, 0.98f, 0.95f), 0.18f, baseTex, tiling: new Vector2(7.47f, 7.47f));
            if (normalTex != null) { mat.SetTexture("_BumpMap", normalTex); mat.SetTextureScale("_BumpMap", new Vector2(4.81f, 4.81f)); mat.EnableKeyword("_NORMALMAP"); mat.SetFloat("_BumpScale", 0.6f); }
            EditorUtility.SetDirty(mat);
            float ratio = Mathf.Clamp01(9000f / DDMeshTools.TriangleCount(full));
            LodPrefab("StonePath", Root + "/Models/Path", Root + "/Prefabs/Paths/StonePathSegment.prefab", full, ratio, new[] { mat }, new[] { 0.12f, 0.04f, 0.005f }, null, true);
            UnityEngine.Object.DestroyImmediate(full);
        }

        // ---- dirt clearing around the signpost (ground_02.glb), flattened and decimated
        static void BuildGroundClearing()
        {
            var doc = DDGlbImporter.Load(Src + "/ground_02.glb");
            var s = Read(doc, p => true, MirrorX);
            var b = s.Bounds();
            var rot = b.size.x >= b.size.z ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
            var vs = s.v.Select(p => rot * (p - b.center)).ToList();
            var b2 = new Bounds(vs[0], Vector3.zero); foreach (var p in vs) b2.Encapsulate(p);
            float scale = 10.5f / b2.size.x;
            const float flatten = 0.14f;
            // The scan is tilted: fit a plane y = a*x + b*z + c (least squares) and keep only the relief.
            double sxx = 0, sxz = 0, szz = 0, sx = 0, sz = 0, sy = 0, sxy = 0, szy = 0; int cnt = vs.Count;
            foreach (var p in vs) { sxx += p.x * p.x; sxz += p.x * p.z; szz += p.z * p.z; sx += p.x; sz += p.z; sy += p.y; sxy += p.x * p.y; szy += p.z * p.y; }
            var A = new Matrix4x4(); A.SetRow(0, new Vector4((float)sxx, (float)sxz, (float)sx, 0)); A.SetRow(1, new Vector4((float)sxz, (float)szz, (float)sz, 0)); A.SetRow(2, new Vector4((float)sx, (float)sz, cnt, 0)); A.SetRow(3, new Vector4(0, 0, 0, 1));
            var coef = A.inverse.MultiplyVector(new Vector3((float)sxy, (float)szy, (float)sy));
            for (int i = 0; i < vs.Count; i++) { float fit = coef.x * vs[i].x + coef.y * vs[i].z + coef.z; vs[i] = new Vector3(vs[i].x * scale, (vs[i].y - fit) * scale * 0.5f + 0.02f, vs[i].z * scale); }
            for (int i = 0; i < s.v.Count; i++) s.v[i] = vs[i];
            var full = ToMesh("DirtClearing", s); full.RecalculateNormals();
            var tex = ExtractImage(doc, 0, Root + "/Models/Ground/Textures/Ground02_basecolor.jpg", false, 2048);
            var mat = DDSceneBuilder.Mat("Materials/Ground/M_DirtClearing", new Color(0.95f, 0.88f, 0.78f), 0.05f, tex);
            float ratio = Mathf.Clamp01(9000f / DDMeshTools.TriangleCount(full));
            LodPrefab("DirtClearing", Root + "/Models/Ground", Root + "/Prefabs/Paths/DirtClearing.prefab", full, ratio, new[] { mat }, new[] { 0.1f, 0.03f, 0.004f });
            UnityEngine.Object.DestroyImmediate(full);
        }

        // ---- home house (Meshy GLB, 1.8M tris -> 60k LOD0)
        static void BuildHomeHouse()
        {
            var doc = DDGlbImporter.Load(Src + "/a-house-3d-model-free/source/Meshy_AI_Create_a_house_0725061720_generate_glb.glb");
            var s = Read(doc, p => true, MirrorX);
            var b = s.Bounds();
            var rot = Quaternion.Euler(0f, HomeYaw, 0f);
            float scale = HomeWidth / Mathf.Max(b.size.x, b.size.z);
            for (int i = 0; i < s.v.Count; i++) { var p = rot * (s.v[i] - b.center); s.v[i] = new Vector3(p.x * scale, p.y * scale + b.size.y * 0.5f * scale, p.z * scale); s.n[i] = rot * s.n[i]; }
            var full = ToMesh("HomeHouse", s);
            Texture2D tex = null;
            try { if (doc.images.Count > 0) tex = ExtractImage(doc, 0, Root + "/Models/Home/Textures/HomeHouse_basecolor.jpg", false, 2048); }
            catch (Exception e) { Note("Embedded house texture unavailable (" + e.Message + "), copying the supplied jpeg"); }
            if (tex == null)
            {
                string src = Src + "/a-house-3d-model-free/textures/Meshy_AI_Create_a_house_0725061720_generate.glb_basecolor.j.jpeg";
                string dst = Root + "/Models/Home/Textures/HomeHouse_basecolor.jpg";
                Directory.CreateDirectory(Path.GetDirectoryName(dst)); File.Copy(src, dst, true);
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport); ConfigureTexture(dst, false, 2048);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
            }
            var mat = DDSceneBuilder.Mat("Materials/Buildings/M_HomeHouse", Color.white, 0.12f, tex, doubleSided: true);
            float ratio = 60000f / DDMeshTools.TriangleCount(full);
            LodPrefab("HomeHouse", Root + "/Models/Home", Root + "/Prefabs/Buildings/HomeHouse.prefab", full, ratio, new[] { mat }, new[] { 0.25f, 0.08f, 0.01f });
            UnityEngine.Object.DestroyImmediate(full);
            RenderSides(HomeHousePrefab(), "home_sides", 16f);
        }
    }
}




