using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Menu step 1: converts exactly the two permitted GLBs (read-only, hashed before and after) into
    /// generated meshes, materials, textures and prefabs, extracts the course visuals and writes the attribution.</summary>
    public static class NumGlbImportMenu
    {
        public static readonly string[] AllowedGlbs = { NumEditorPaths.CartGlb, NumEditorPaths.PackGlb };
        public static string LastReport = "";

        [MenuItem("Tools/Teaching & Learning/Non-Uniform Motion/1 Import Allowed GLBs", false, 1)]
        public static void MenuImport()
        {
            bool ok = ImportAll(out string report);
            Debug.Log("[Non-Uniform Motion] GLB import\n" + report);
            EditorUtility.DisplayDialog("Non-Uniform Motion", ok ? "GLBs converted. See the Console for the report." : "GLB conversion reported errors. See the Console.", "OK");
        }

        public static string Sha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var h = sha.ComputeHash(fs);
                var sb = new StringBuilder();
                foreach (var b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static Dictionary<string, string> HashSources()
        {
            var d = new Dictionary<string, string>();
            foreach (var p in AllowedGlbs) { d[p] = Sha256(p); d[p + ".meta"] = Sha256(p + ".meta"); }
            return d;
        }

        public static bool ImportAll(out string report)
        {
            var sb = new StringBuilder();
            bool ok = true;
            var before = HashSources();
            var attributions = new List<Dictionary<string, string>>();
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var dir in new[] { NumEditorPaths.GeneratedMeshes, NumEditorPaths.GeneratedMaterials, NumEditorPaths.GeneratedTextures, NumEditorPaths.GeneratedPrefabs, NumEditorPaths.Documentation })
                    NumEditorPaths.EnsureFolder(dir);
            }
            finally { AssetDatabase.StopAssetEditing(); }

            var cart = NumGlbReader.ReadFile(NumEditorPaths.CartGlb);
            var cartResult = NumGlbPrefabBuilder.Build(cart, "NUM_Cart", NumEditorPaths.CartPrefab);
            sb.AppendLine(Describe("cart", cart, cartResult));
            attributions.Add(cart.Attribution());

            var pack = NumGlbReader.ReadFile(NumEditorPaths.PackGlb);
            var packResult = NumGlbPrefabBuilder.Build(pack, "NUM_Pack", NumEditorPaths.PackPrefab);
            sb.AppendLine(Describe("pack", pack, packResult));
            attributions.Add(pack.Attribution());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (cartResult.missingMeshes + cartResult.missingMaterials + packResult.missingMeshes + packResult.missingMaterials > 0)
            {
                ok = false;
                sb.AppendLine("ERROR: prefab integrity check found missing meshes/materials");
            }
            var packPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NumEditorPaths.PackPrefab);
            if (packPrefab == null || !NumGlbCourseExtractor.Extract(packPrefab, sb)) { ok = false; sb.AppendLine("ERROR: course extraction failed"); }

            File.WriteAllText(NumEditorPaths.Documentation + "/ThirdPartyAttribution.md", AttributionMarkdown(attributions));
            AssetDatabase.ImportAsset(NumEditorPaths.Documentation + "/ThirdPartyAttribution.md");

            var after = HashSources();
            foreach (var kv in before)
            {
                bool same = after[kv.Key] == kv.Value;
                sb.AppendLine($"{(same ? "unchanged" : "CHANGED")}  {kv.Key}  sha256 {kv.Value}");
                if (!same) ok = false;
            }
            report = sb.ToString();
            LastReport = report;
            return ok;
        }

        static string Describe(string label, NumGlbDocument doc, NumGlbPrefabBuilder.Result r)
        {
            return $"{label}: GLB v{doc.Version}, {doc.Nodes.Count} nodes, {doc.Meshes.Count} meshes, {doc.Materials.Count} materials, {doc.Images.Count} images -> " +
                   $"{r.prefabPath}: {r.nodes} nodes, {r.stats.primitives} primitives, {r.stats.triangles} triangles, {r.stats.vertices} vertices, " +
                   $"{r.stats.uint32Meshes} UInt32 meshes, {r.stats.rebuiltNormals} rebuilt normals, missing meshes {r.missingMeshes}, missing materials {r.missingMaterials}";
        }

        public static string AttributionText(IList<Dictionary<string, string>> list, bool markdown)
        {
            var sb = new StringBuilder();
            foreach (var a in list)
            {
                a.TryGetValue("title", out string title);
                a.TryGetValue("author", out string author);
                a.TryGetValue("license", out string license);
                a.TryGetValue("source", out string source);
                if (markdown)
                {
                    sb.AppendLine($"## {title}");
                    sb.AppendLine();
                    sb.AppendLine($"- Author: {author}");
                    sb.AppendLine($"- License: {license}");
                    sb.AppendLine($"- Source: {source}");
                    sb.AppendLine("- Changes: converted from GLB to Unity meshes/materials by the lesson's local importer; course pieces selected and re-centred; no geometry edits.");
                    sb.AppendLine();
                }
                else sb.AppendLine($"<b>{title}</b> by {author}\n{license}\n<size=80%>{source}</size>\n");
            }
            return sb.ToString();
        }

        public static string AttributionMarkdown(IList<Dictionary<string, string>> list)
        {
            return "# Third-party attribution\n\nThis lesson uses the following models from the permitted folder `Assets/Game_Assets/Non Uniform Motion`. " +
                   "The text below was generated from the metadata embedded in each GLB (nothing was downloaded).\n\n" + AttributionText(list, true);
        }

        public static string InGameCredits()
        {
            var list = new List<Dictionary<string, string>>();
            foreach (var p in AllowedGlbs) list.Add(NumGlbReader.ReadFile(p).Attribution());
            return "<color=#FFC928><b>CREDITS</b></color>\n\n" + AttributionText(list, false) + "Built for the Teaching & Learning VR physics series.";
        }
    }
}