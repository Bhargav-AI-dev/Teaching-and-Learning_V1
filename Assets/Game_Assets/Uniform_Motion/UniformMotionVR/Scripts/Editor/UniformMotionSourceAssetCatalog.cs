using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>Exact read-only source paths (the uploaded Uniform Motion assets) and their validation. The feature
    /// folder UniformMotionVR is the only place new files are written.</summary>
    public static class UniformMotionSourceAssetCatalog
    {
        public const string ScenePath = "Assets/Scenes/Unfirom_Motion.unity";
        const string GameAssetsSource = "Assets/Game_Assets/Uniform_Motion";
        const string LegacySource = "Assets/Uniform_Motion";

        public static string SourceRoot => AssetDatabase.IsValidFolder(GameAssetsSource) ? GameAssetsSource : LegacySource;
        public static string FeatureRoot => SourceRoot + "/UniformMotionVR";
        public static string Generated => FeatureRoot + "/Generated";

        public static string BallGlb => SourceRoot + "/Juggling ball by Poly by Google - cYbPVv0xBbK.glb";
        public static string TargetArchive => SourceRoot + "/archery-target-low-poly/source/archery target.rar";
        public static string TargetTextures => SourceRoot + "/archery-target-low-poly/textures";
        public static string EnvironmentPrefabs => SourceRoot + "/LowPoly Environment Pack/Prefabs";

        public static readonly string[] EnvironmentNames =
        {
            "Bush_1", "Bush_2", "Bush_3", "Environment_1", "Grass_1", "Grass_2", "Log_1", "Log_2", "Log_3",
            "Mounting_1", "Mounting_2", "Mounting_3", "Plant_1", "Plant_2", "Plant_3", "Plant_4", "Plant_5", "Plant_6", "Plant_7",
            "Rock_1", "Rock_2", "Rock_3", "Rock_4", "Rock_5", "Rock_6", "Stone_1", "Terrain_1", "Terrain_2", "Tree_1", "Tree_2", "Tree_3"
        };

        public static string EnvironmentPrefab(string name) { return EnvironmentPrefabs + "/" + name + ".prefab"; }

        /// <summary>True for an uploaded source asset (inside the source root but outside the new feature folder).</summary>
        public static bool IsSourceAsset(string path)
        {
            return path.StartsWith(SourceRoot + "/") && !path.StartsWith(FeatureRoot + "/");
        }

        public static bool IsFeatureAsset(string path) { return path.StartsWith(FeatureRoot + "/") || path == ScenePath; }

        public static List<string> Validate()
        {
            var missing = new List<string>();
            if (!File.Exists(BallGlb)) missing.Add(BallGlb);
            if (!File.Exists(TargetArchive)) missing.Add(TargetArchive);
            foreach (var n in EnvironmentNames) if (!File.Exists(EnvironmentPrefab(n))) missing.Add(EnvironmentPrefab(n));
            if (!File.Exists(ScenePath)) missing.Add(ScenePath);
            return missing;
        }

        public static string Sha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var s = File.OpenRead(path))
            {
                var h = sha.ComputeHash(s);
                var sb = new System.Text.StringBuilder(64);
                foreach (var x in h) sb.Append(x.ToString("X2"));
                return sb.ToString();
            }
        }

        /// <summary>Hashes of every uploaded source file (excluding the feature folder) for the integrity report.</summary>
        public static SortedDictionary<string, string> HashSources()
        {
            var result = new SortedDictionary<string, string>();
            string feature = FeatureRoot.Replace('\\', '/');
            foreach (var f in Directory.GetFiles(SourceRoot, "*", SearchOption.AllDirectories))
            {
                string p = f.Replace('\\', '/');
                if (p.StartsWith(feature + "/") || p == feature + ".meta") continue;
                result[p] = Sha256(p);
            }
            return result;
        }
    }
}