using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;

namespace DistanceDisplacement.Editor
{
    /// <summary>
    /// Tools/Distance And Displacement/1. Prepare Assets. Reads the read-only sources in
    /// "Assets/Distance and Displacement/" and writes every derived model, texture, material, prefab,
    /// sound and font under Assets/DistanceDisplacement/. Source files and their import settings are never touched.
    /// </summary>
    public static partial class DDAssetPrep
    {
        static string Src => AssetDatabase.IsValidFolder("Assets/Game_Assets/Distance and Displacement") ? "Assets/Game_Assets/Distance and Displacement" : "Assets/Distance and Displacement";
        const string Root = DDSceneBuilder.Root;
        public const float StoneTileLength = 5f;
        public const float CabinWidth = 7.4f;
        public const float HomeWidth = 9.0f;
        // Which way the source models face (degrees about Y) so the door looks at the player. Chosen from the side renders.
        public static float CabinYaw = -90f;
        public static float CabinDoorX = 0f;
        public static float HomeYaw = 0f;
        static readonly string FontPath = Root + "/Fonts/DD_LiberationSans_SDF.asset";
        static readonly List<string> report = new List<string>();

        [MenuItem("Tools/Distance And Displacement/1. Prepare Assets", priority = 1)]
        public static void PrepareMenu() { PrepareAll(); EditorUtility.DisplayDialog("Distance And Displacement", "Assets prepared.\n\n" + string.Join("\n", report.Take(20)), "OK"); }

        public static void BatchPrepare()
        {
            try { PrepareAll(); EditorApplication.Exit(0); }
            catch (Exception e) { File.WriteAllText(DDSceneBuilder.WorkPath + "/prep-error.txt", e.ToString()); Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void EnsurePrepared()
        {
            if (Font() == null || CabinPrefab() == null || HomeHousePrefab() == null || NeighbourHousePrefab() == null || StoneSegmentPrefab() == null
                || GroundClearingPrefab() == null || MarkerPrefab() == null || Clip("wind") == null) PrepareAll();
        }

        public static void PrepareAll()
        {
            report.Clear();
            var args = Environment.GetCommandLineArgs();
            Directory.CreateDirectory(DDSceneBuilder.WorkPath);
            if (!args.Contains("-ddSkipFont") || Font() == null) BuildFont();
            DirtTexture(true);
            WaterNormal(true);
            BuildAudio();
            BuildMarkerPrefab();
            if (!args.Contains("-ddSkipCabin") || CabinPrefab() == null) BuildCabin();
            if (!args.Contains("-ddSkipStone") || StoneSegmentPrefab() == null) BuildStoneSegment();
            if (!args.Contains("-ddSkipGround") || GroundClearingPrefab() == null) BuildGroundClearing();
            if (!args.Contains("-ddSkipHome") || HomeHousePrefab() == null) BuildHomeHouse();
            if (!args.Contains("-ddSkipUsa") || NeighbourHousePrefab() == null) BuildNeighbourHouse();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            File.AppendAllLines(DDSceneBuilder.WorkPath + "/prep-log.txt", report);
        }

        static void Note(string s) { report.Add(s); Debug.Log("[DD prep] " + s); }

        public static TMP_FontAsset Font() => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        public static GameObject CabinPrefab() => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Buildings/DestinationCabin.prefab");
        public static GameObject HomeHousePrefab() => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Buildings/HomeHouse.prefab");
        public static GameObject NeighbourHousePrefab() => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Buildings/NeighbourHouse.prefab");
        public static GameObject StoneSegmentPrefab() => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Paths/StonePathSegment.prefab");
        public static GameObject GroundClearingPrefab() => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Paths/DirtClearing.prefab");
        public static GameObject MarkerPrefab() => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Markers/DistanceStone.prefab");
        public static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/" + name + ".wav");

        public static float StoneTopY
        {
            get
            {
                var m = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Models/Path/StonePath_LOD0.asset");
                return m != null ? m.bounds.max.y : 0.045f;
            }
        }

        static void BuildFont()
        {
            var ttf = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            if (ttf == null) throw new FileNotFoundException("LiberationSans.ttf (TextMesh Pro essentials) is required.");
            if (Font() != null) AssetDatabase.DeleteAsset(FontPath);
            Directory.CreateDirectory(Path.GetDirectoryName(FontPath));
            var fa = TMP_FontAsset.CreateFontAsset(ttf, 96, 10, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
            fa.name = "DD_LiberationSans_SDF";
            AssetDatabase.CreateAsset(fa, FontPath);
            fa.atlasTextures[0].name = fa.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            string chars = new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray()) + "—–•·…’‘“”°×→←↑²é";
            fa.TryAddCharacters(chars, out string missing);
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            Note("Font: DD_LiberationSans_SDF static, " + fa.characterTable.Count + " glyphs" + (string.IsNullOrEmpty(missing) ? "" : ", missing '" + missing + "'"));
        }

        public static Texture2D DirtTexture(bool rebuild = false)
        {
            string path = Root + "/Materials/Paths/T_DirtNoise.png";
            if (!rebuild && File.Exists(path)) return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            const int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGB24, false);
            var rng = new System.Random(5);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float p = Tile(x, y, n, 0.035f) * 0.55f + Tile(x, y, n, 0.11f) * 0.3f + (float)rng.NextDouble() * 0.15f;
                    float v = 0.78f + 0.24f * p;
                    if (rng.NextDouble() < 0.012) v *= 0.7f;
                    tex.SetPixel(x, y, new Color(v, v * 0.98f, v * 0.95f));
                }
            return SaveTexture(tex, path, false, 512);
        }

        public static Texture2D WaterNormal(bool rebuild = false)
        {
            string path = Root + "/Materials/Water/T_WaterNormal.png";
            if (!rebuild && File.Exists(path)) return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            const int n = 256;
            var h = new float[n, n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) h[x, y] = Tile(x, y, n, 0.05f) + 0.5f * Tile(x + 31, y + 17, n, 0.12f);
            var tex = new Texture2D(n, n, TextureFormat.RGB24, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = h[(x + 1) % n, y] - h[(x + n - 1) % n, y], dy = h[x, (y + 1) % n] - h[x, (y + n - 1) % n];
                    var nn = new Vector3(-dx * 4f, -dy * 4f, 1f).normalized;
                    tex.SetPixel(x, y, new Color(nn.x * 0.5f + 0.5f, nn.y * 0.5f + 0.5f, nn.z * 0.5f + 0.5f));
                }
            return SaveTexture(tex, path, true, 256);
        }

        /// <summary>Tileable value noise (wraps at n pixels).</summary>
        static float Tile(int x, int y, int n, float freq)
        {
            int cells = Mathf.Max(2, Mathf.RoundToInt(n * freq));
            float fx = x / (float)n * cells, fy = y / (float)n * cells;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0;
            float H(int i, int j) { i = ((i % cells) + cells) % cells; j = ((j % cells) + cells) % cells; uint s = (uint)(i * 73856093 ^ j * 19349663); s ^= s >> 13; s *= 0x5bd1e995; s ^= s >> 15; return (s & 0xffff) / 65535f; }
            tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
            return Mathf.Lerp(Mathf.Lerp(H(x0, y0), H(x0 + 1, y0), tx), Mathf.Lerp(H(x0, y0 + 1), H(x0 + 1, y0 + 1), tx), ty);
        }

        static Texture2D SaveTexture(Texture2D tex, string path, bool normal, int max)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ConfigureTexture(path, normal, max);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void ConfigureTexture(string path, bool normal, int max)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) return;
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !normal;
            imp.maxTextureSize = Mathf.Min(max, 2048);
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.textureCompression = TextureImporterCompression.Compressed;
            var android = imp.GetPlatformTextureSettings("Android");
            android.overridden = true; android.maxTextureSize = Mathf.Min(max, 2048); android.format = TextureImporterFormat.ASTC_6x6;
            imp.SetPlatformTextureSettings(android);
            imp.SaveAndReimport();
        }

        static Texture2D ExtractImage(DDGlbImporter.Document doc, int imageIndex, string path, bool normal, int max)
        {
            var bytes = doc.ImageBytes(imageIndex, out string ext);
            path = Path.ChangeExtension(path, ext);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!File.Exists(path) || new FileInfo(path).Length != bytes.Length) File.WriteAllBytes(path, bytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ConfigureTexture(path, normal, max);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}



