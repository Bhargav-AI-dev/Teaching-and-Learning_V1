using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>
    /// Step 1-2 of the build: converts the three permitted GLBs, extracts the cube visuals, derives the red/white blaster,
    /// and wraps chosen FBX sub-meshes into normalised prefabs with local URP materials. Source files are only read.
    /// </summary>
    public static class EomPrefabBuilder
    {
        public const string PrefabsEnv = EomEditorPaths.Prefabs + "/Environment";
        public const string BlasterPrefab = EomEditorPaths.Prefabs + "/Eom_Blaster.prefab";
        public const string RoomPrefab = EomEditorPaths.Prefabs + "/Environment/Eom_LabPod.prefab";
        public const string CubeMaterial = EomEditorPaths.Materials + "/Eom_CubeBlocks.mat";
        public static readonly StringBuilder Log = new StringBuilder();

        public sealed class ImportReport
        {
            public EomGlbPrefabBuilder.Result Blaster, Cubes, Room;
            public EomCubeVisualExtractor.Extraction CubeExtraction;
            public List<string> HashProblems = new List<string>();
        }

        // ------------------------------------------------------------------ GLB import
        public static ImportReport ImportAllowedModels()
        {
            Log.Length = 0;
            var rep = new ImportReport();
            rep.HashProblems = EomSourceAssetManifest.VerifyHashes();
            foreach (var p in rep.HashProblems) Debug.LogWarning("[Eom] source check: " + p);
            rep.Room = EomGlbPrefabBuilder.Build(EomEditorPaths.RoomGlb, "Room");
            rep.Cubes = EomGlbPrefabBuilder.Build(EomEditorPaths.CubesGlb, "Cubes");
            rep.Blaster = EomGlbPrefabBuilder.Build(EomEditorPaths.BlasterGlb, "Blaster");
            foreach (var r in new[] { rep.Room, rep.Cubes, rep.Blaster })
            {
                EomSourceAssetManifest.FillCredits(r.GlbPath, r.Document);
                Log.AppendLine(r.GlbPath + ": nodes " + r.Nodes + ", primitives " + r.Primitives + ", triangles " + r.Triangles + ", vertices " + r.Vertices + ", materials " + r.Materials.Count + " -> " + r.PrefabPath);
            }
            // cube visuals
            var cubeDoc = rep.Cubes.Document;
            int baseImg = cubeDoc.ImageOf(cubeDoc.Materials[0].BaseColorTexture);
            var readable = baseImg >= 0 ? rep.Cubes.Textures.DecodeImage(baseImg) : null;
            rep.CubeExtraction = EomCubeVisualExtractor.Extract(rep.Cubes.MeshData, readable);
            if (readable != null) Object.DestroyImmediate(readable);
            var cubeMat = AssetDatabase.LoadAssetAtPath<Material>(CubeMaterial);
            if (cubeMat == null) { cubeMat = new Material(rep.Cubes.Materials[0]); AssetDatabase.CreateAsset(cubeMat, CubeMaterial); }
            else EditorUtility.CopySerialized(rep.Cubes.Materials[0], cubeMat);
            EomGlbMaterialBuilder.SetSurface(cubeMat, false, false); // texture alpha is opaque; blocks render opaque
            cubeMat.name = "Eom_CubeBlocks";
            EditorUtility.SetDirty(cubeMat);
            var sb = new StringBuilder("cube components " + rep.CubeExtraction.Components + ":");
            foreach (var kv in rep.CubeExtraction.Counts) sb.Append(' ').Append(kv.Key).Append('=').Append(kv.Value);
            Log.AppendLine(sb.ToString() + " " + rep.CubeExtraction.Notes);
            BuildBlaster(rep.Blaster);
            BuildRoom(rep.Room);
            File.WriteAllText(EomEditorPaths.Documentation + "/ThirdPartyAttribution.md", EomSourceAssetManifest.AttributionMarkdown());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Eom] import:\n" + Log);
            return rep;
        }

        /// <summary>Teal body to white, warm stripes to red; darks stay dark (derived texture only).</summary>
        public static Color32 RedWhite(Color32 c)
        {
            float h, s, v;
            Color.RGBToHSV(c, out h, out s, out v);
            float deg = h * 360f;
            if (v < 0.18f) return c;
            if (deg >= 160f && deg <= 230f) { float w = Mathf.Lerp(0.78f, 0.98f, Mathf.Clamp01(v * 1.6f)); return new Color(w, w, w * 0.98f, c.a / 255f); }
            if (s > 0.25f && (deg <= 60f || deg >= 330f)) return new Color(Mathf.Clamp01(0.55f + v * 0.5f), 0.08f, 0.06f, c.a / 255f);
            return c;
        }

        static void BuildBlaster(EomGlbPrefabBuilder.Result r)
        {
            var doc = r.Document;
            int img = doc.ImageOf(doc.Materials[0].BaseColorTexture);
            var src = r.Textures.DecodeImage(img);
            var px = src.GetPixels32();
            for (int i = 0; i < px.Length; i++) px[i] = RedWhite(px[i]);
            var outTex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            outTex.SetPixels32(px); outTex.Apply(false);
            var derived = r.Textures.SaveGenerated("Blaster_RedWhite_BaseColor", outTex, true);
            Object.DestroyImmediate(src); Object.DestroyImmediate(outTex);
            var mat = EomGlbMaterialBuilder.Build(doc, 0, r.Textures, EomEditorPaths.Materials + "/Eom_BlasterRedWhite.mat", derived);

            // bounds of the converted mesh
            var b = new Bounds(r.MeshData[0].Positions[0], Vector3.zero);
            foreach (var d in r.MeshData) foreach (var p in d.Positions) b.Encapsulate(p);
            // barrel along the longest horizontal axis; the grip hangs below toward the back
            bool alongZ = b.size.z >= b.size.x;
            Vector3 low = Vector3.zero; int nLow = 0;
            foreach (var d in r.MeshData) foreach (var p in d.Positions) if (p.y < b.center.y - b.extents.y * 0.3f) { low += p; nLow++; }
            low = nLow > 0 ? low / nLow : b.center;
            float forwardSign = alongZ ? Mathf.Sign(b.center.z - low.z) : Mathf.Sign(b.center.x - low.x);
            if (forwardSign == 0) forwardSign = 1;
            float length = alongZ ? b.size.z : b.size.x;
            float scale = 0.24f / length;
            var root = new GameObject("Eom_Blaster");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            // rotate so the barrel points +Z, then scale; grip point sits at the root origin
            Quaternion rot = alongZ ? (forwardSign > 0 ? Quaternion.identity : Quaternion.Euler(0, 180, 0)) : (forwardSign > 0 ? Quaternion.Euler(0, -90, 0) : Quaternion.Euler(0, 90, 0));
            // grip centroid sits at the root origin: visual = rot * (p - low) * scale
            visual.transform.localRotation = rot;
            visual.transform.localScale = Vector3.one * scale;
            visual.transform.localPosition = -(rot * low) * scale;
            for (int i = 0; i < r.MeshData.Count; i++)
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(EomEditorPaths.Meshes + "/" + r.MeshData[i].Name + ".asset");
                var go = new GameObject(r.MeshData[i].Name);
                go.transform.SetParent(visual.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            float muzzleY = b.max.y - b.extents.y * 0.35f;
            Vector3 muzzleSrc = alongZ ? new Vector3(b.center.x, muzzleY, forwardSign > 0 ? b.max.z : b.min.z) : new Vector3(forwardSign > 0 ? b.max.x : b.min.x, muzzleY, b.center.z);
            Vector3 muzzleLocal = rot * (muzzleSrc - low) * scale;
            var muzzle = new GameObject("MuzzleAnchor");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = muzzleLocal;
            var col = root.AddComponent<BoxCollider>();
            var size = rot * b.size * scale;
            col.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            col.center = rot * (b.center - low) * scale;
            col.isTrigger = true;
            EomEditorKit.SavePrefab(root, BlasterPrefab);
            Object.DestroyImmediate(root);
            Log.AppendLine("blaster: bounds " + b.size.ToString("F3") + " barrel " + (alongZ ? "z" : "x") + " sign " + forwardSign + " scale " + scale.ToString("F3") + " muzzle " + muzzleLocal.ToString("F3"));
        }

        static void BuildRoom(EomGlbPrefabBuilder.Result r)
        {
            var root = new GameObject("Eom_LabPod");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(r.Prefab);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = "SuppliedRoom";
            var b = Bounds(inst);
            inst.transform.SetParent(root.transform, false);
            inst.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            EomEditorKit.SavePrefab(root, RoomPrefab);
            Object.DestroyImmediate(root);
            Log.AppendLine("room: bounds " + b.size.ToString("F2"));
        }

        public static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // ------------------------------------------------------------------ FBX-derived prefabs
        static Texture2D Tex(string file) { return AssetDatabase.LoadAssetAtPath<Texture2D>(EomEditorPaths.InteriorTextures + "/" + file); }

        /// <summary>
        /// Inspects a supplied "Bump" image. A tangent-space normal map averages blue-ish (R,G about 0.5, B high) and is copied;
        /// a greyscale height map is converted to a normal map with a Sobel filter. The result is a new local NormalMap asset.
        /// </summary>
        public static Texture2D DerivedNormal(string file, float strength)
        {
            string src = EomEditorPaths.InteriorTextures + "/" + file;
            string outPath = EomEditorPaths.Textures + "/Interior/" + Path.GetFileNameWithoutExtension(file) + "_EomNormal.png";
            EomEditorPaths.EnsureFolder(EomEditorPaths.Textures + "/Interior");
            if (!File.Exists(outPath))
            {
                var t = EomGlbTextureBuilder.Decode(File.ReadAllBytes(src));
                var px = t.GetPixels32();
                double r = 0, g = 0, bl = 0, spread = 0;
                foreach (var p in px) { r += p.r; g += p.g; bl += p.b; spread += System.Math.Abs(p.r - p.b); }
                r /= px.Length * 255.0; g /= px.Length * 255.0; bl /= px.Length * 255.0; spread /= px.Length * 255.0;
                bool isNormal = bl > 0.7 && System.Math.Abs(r - 0.5) < 0.15 && System.Math.Abs(g - 0.5) < 0.15;
                Log.AppendLine("bump " + file + ": mean " + r.ToString("F2") + "," + g.ToString("F2") + "," + bl.ToString("F2") + " -> " + (isNormal ? "tangent-space normal map (copied)" : "height map (converted with Sobel)"));
                Texture2D outTex;
                if (isNormal) outTex = t;
                else
                {
                    int w = t.width, h = t.height;
                    var o = new Color32[px.Length];
                    System.Func<int, int, float> H = (x, y) => { x = (x + w) % w; y = (y + h) % h; var c = px[y * w + x]; return (c.r + c.g + c.b) / 765f; };
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            float dx = (H(x + 1, y - 1) + 2 * H(x + 1, y) + H(x + 1, y + 1)) - (H(x - 1, y - 1) + 2 * H(x - 1, y) + H(x - 1, y + 1));
                            float dy = (H(x - 1, y + 1) + 2 * H(x, y + 1) + H(x + 1, y + 1)) - (H(x - 1, y - 1) + 2 * H(x, y - 1) + H(x + 1, y - 1));
                            var n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                            o[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                        }
                    outTex = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
                    outTex.SetPixels32(o); outTex.Apply(false);
                    Object.DestroyImmediate(t);
                }
                File.WriteAllBytes(outPath, outTex.EncodeToPNG());
                Object.DestroyImmediate(outTex);
                AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceUpdate);
            }
            var imp = (TextureImporter)AssetImporter.GetAtPath(outPath);
            if (imp != null && (imp.textureType != TextureImporterType.NormalMap || imp.maxTextureSize != 1024))
            { imp.textureType = TextureImporterType.NormalMap; imp.maxTextureSize = 1024; imp.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        public static Dictionary<string, Material> InteriorMaterials()
        {
            var d = new Dictionary<string, Material>();
            d["Platforms"] = EomEditorKit.Textured("Eom_DeckFloor", Tex("floor_straight_Diffuse.png"), DerivedNormal("floor_straight_Bump.png", 2f), new Color(0.82f, 0.84f, 0.88f), 0.35f, 0.55f, Vector2.one);
            d["Walls_Straight"] = EomEditorKit.Textured("Eom_Wall", Tex("wall_straight_Difuse_00.png"), DerivedNormal("wall_straight_Bump.png", 2f), Color.white, 0.3f, 0.4f, Vector2.one, Tex("wall_straight_Emissive_00.png"), new Color(0.6f, 0.8f, 1f));
            d["Doors"] = EomEditorKit.Textured("Eom_Door", Tex("doors_Diffuse_00.png"), DerivedNormal("doors_Bump_01.png", 2f), Color.white, 0.35f, 0.5f, Vector2.one);
            d["Doorways"] = EomEditorKit.Textured("Eom_Doorway", Tex("doorways_Diffuse_00.png"), DerivedNormal("doorways_Bump_00.png", 2f), Color.white, 0.35f, 0.5f, Vector2.one, Tex("doorways_Emission_00.png"), new Color(1f, 0.7f, 0.3f));
            d["Crates_00"] = EomEditorKit.Textured("Eom_Crates", Tex("crates_Diffuse_00.png"), DerivedNormal("crates_Bump_00.png", 2f), Color.white, 0.25f, 0.2f, Vector2.one);
            d["Material #27"] = EomEditorKit.Lit("Eom_Ceiling", EomEditorKit.Hex(0x5A616C), 0.3f, 0.4f);
            return d;
        }

        public static Dictionary<string, Material> LabMaterials()
        {
            var d = new Dictionary<string, Material>();
            d["wood"] = EomEditorKit.Lit("Eom_LabWood", EomEditorKit.Hex(0x9A6434), 0.3f);
            d["brass"] = EomEditorKit.Lit("Eom_LabBrass", EomEditorKit.Hex(0xC8A040), 0.6f, 0.8f);
            d["black"] = EomEditorKit.Lit("Eom_LabBlack", EomEditorKit.Hex(0x1C1E22), 0.4f, 0.3f);
            d["white1"] = EomEditorKit.Lit("Eom_LabWhite", EomEditorKit.Hex(0xE8EAEE), 0.4f);
            d["glass"] = EomEditorKit.Lit("Eom_LabGlass", new Color(0.7f, 0.9f, 1f), 0.9f, 0.1f, new Color(0.1f, 0.25f, 0.3f));
            d["keyboard1"] = EomEditorKit.Lit("Eom_LabKeyboard", EomEditorKit.Hex(0x2A2D33), 0.3f);
            d["monitor"] = EomEditorKit.Lit("Eom_LabMonitor", EomEditorKit.Hex(0x1A2A40), 0.7f, 0.2f, EomEditorKit.Hex(0x10305A));
            d["pillows"] = EomEditorKit.Lit("Eom_LabCushion", EomEditorKit.Hex(0x23406E), 0.2f);
            d["bin"] = EomEditorKit.Lit("Eom_LabBin", EomEditorKit.Hex(0x707780), 0.4f, 0.5f);
            d["lambert39"] = EomEditorKit.Lit("Eom_LabFridge", EomEditorKit.Hex(0xDADDE2), 0.5f, 0.2f);
            return d;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var f = FindDeep(c, name); if (f != null) return f; }
            return null;
        }

        /// <summary>Copies a sub-tree's meshes (references, not edits) into a new prefab with bottom-centre pivot and the given size scale.</summary>
        public static GameObject ExtractFbx(string fbxPath, string[] childNames, string prefabName, float scale, Dictionary<string, Material> mats)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (model == null) throw new System.InvalidOperationException("FBX not loaded: " + fbxPath);
            var inst = Object.Instantiate(model);
            inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
            var root = new GameObject(prefabName);
            var holder = new GameObject("Geometry");
            holder.transform.SetParent(root.transform, false);
            int copied = 0;
            foreach (var cn in childNames)
            {
                var child = FindDeep(inst.transform, cn);
                if (child == null) { Debug.LogWarning("[Eom] FBX child not found: " + cn); continue; }
                foreach (var mf in child.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr == null || mf.sharedMesh == null) continue;
                    var go = new GameObject(mf.name);
                    go.transform.SetParent(holder.transform, false);
                    var m = mf.transform.localToWorldMatrix;
                    go.transform.localPosition = m.GetColumn(3);
                    go.transform.localRotation = m.rotation;
                    go.transform.localScale = m.lossyScale;
                    go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    var nr = go.AddComponent<MeshRenderer>();
                    var src = mr.sharedMaterials;
                    var dst = new Material[src.Length];
                    for (int i = 0; i < src.Length; i++)
                    {
                        Material mapped = null;
                        if (src[i] != null && mats != null) mats.TryGetValue(src[i].name.Replace(" (Instance)", string.Empty), out mapped);
                        dst[i] = mapped != null ? mapped : src[i];
                    }
                    nr.sharedMaterials = dst;
                    copied++;
                }
            }
            Object.DestroyImmediate(inst);
            var bnd = Bounds(holder);
            holder.transform.localPosition = new Vector3(-bnd.center.x, -bnd.min.y, -bnd.center.z);
            root.transform.localScale = Vector3.one;
            holder.transform.localScale = Vector3.one;
            if (scale != 1f) { holder.transform.localScale = Vector3.one * scale; holder.transform.localPosition *= scale; }
            var path = PrefabsEnv + "/" + prefabName + ".prefab";
            var saved = EomEditorKit.SavePrefab(root, path);
            Log.AppendLine("fbx " + prefabName + ": " + copied + " renderers, size " + (bnd.size * scale).ToString("F2"));
            Object.DestroyImmediate(root);
            return saved;
        }

        public static void BuildFbxPrefabs()
        {
            var interior = InteriorMaterials();
            var lab = LabMaterials();
            ExtractFbx(EomEditorPaths.InteriorFbx, new[] { "FloorCeilings_9" }, "Eom_DeckTiles", 1f, interior);
            ExtractFbx(EomEditorPaths.InteriorFbx, new[] { "Doorways" }, "Eom_Doorway", 1f, interior);
            ExtractFbx(EomEditorPaths.InteriorFbx, new[] { "Doors" }, "Eom_Doors", 1f, interior);
            ExtractFbx(EomEditorPaths.InteriorFbx, new[] { "Walls_6" }, "Eom_Walls", 1f, interior);
            ExtractFbx(EomEditorPaths.InteriorFbx, new[] { "Crates" }, "Eom_Crates", 1f, interior);
            ExtractFbx(EomEditorPaths.InteriorFbx, new[] { "SlidingDoor_Window" }, "Eom_SlidingWindow", 1f, interior);
            ExtractFbx(EomEditorPaths.LabFbx, new[] { "desk" }, "Eom_LabDesk", 11f, lab);
            ExtractFbx(EomEditorPaths.LabFbx, new[] { "stool" }, "Eom_LabStool", 11f, lab);
            ExtractFbx(EomEditorPaths.LabFbx, new[] { "Monitor", "keyboard", "Mouse" }, "Eom_LabComputer", 11f, lab);
            ExtractFbx(EomEditorPaths.LabFbx, new[] { "Beaker", "smallBeaker", "glass1", "equipment" }, "Eom_LabGlassware", 11f, lab);
            ExtractFbx(EomEditorPaths.LabFbx, new[] { "fridge" }, "Eom_LabFridge", 11f, lab);
            ExtractFbx(EomEditorPaths.LabFbx, new[] { "round_bin" }, "Eom_LabBin", 11f, lab);
            AssetDatabase.SaveAssets();
            Debug.Log("[Eom] fbx prefabs:\n" + Log);
        }
    }
}