using System.IO;
using UnityEditor;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Every path this lesson's editor tools read or write. Writes only go below <see cref="Root"/> and the scene.</summary>
    public static class NumEditorPaths
    {
        public const string SourceArt = "Assets/Game_Assets/Non Uniform Motion";
        public const string CartGlb = SourceArt + "/roller_coaster_cart.glb";
        public const string PackGlb = SourceArt + "/roller_coaster_pack.glb";
        public const string Root = SourceArt + "/NonUniformMotionVR";
        public const string Generated = Root + "/Generated";
        public const string GeneratedMeshes = Generated + "/Meshes";
        public const string GeneratedMaterials = Generated + "/Materials";
        public const string GeneratedTextures = Generated + "/Textures";
        public const string GeneratedPrefabs = Generated + "/Prefabs";
        public const string Config = Root + "/Config";
        public const string Materials = Root + "/Materials";
        public const string Prefabs = Root + "/Prefabs";
        public const string UI = Root + "/UI";
        public const string Documentation = Root + "/Documentation";
        public const string ScenePath = "Assets/Scenes/Non_Unifrom_Motion.unity";
        public const string SceneGuid = "a77222c4a3166874090059cdb88fc484";
        public const string CartPrefab = GeneratedPrefabs + "/NUM_Cart_Full.prefab";
        public const string PackPrefab = GeneratedPrefabs + "/NUM_Pack_FullCatalog.prefab";
        public const string HillPrefab = GeneratedPrefabs + "/NUM_Pack_HillCourse.prefab";
        public const string HelixPrefab = GeneratedPrefabs + "/NUM_Pack_Helix.prefab";
        public const string LoopPrefab = GeneratedPrefabs + "/NUM_Pack_LoopGroup.prefab";
        public const string ReportFolder = "Logs/NonUniformMotionVR";

        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>True when an asset path is inside this lesson's writable area.</summary>
        public static bool IsWritable(string assetPath)
        {
            assetPath = assetPath.Replace('\\', '/');
            return assetPath == ScenePath || assetPath.StartsWith(Root + "/") || assetPath == Root;
        }
    }
}