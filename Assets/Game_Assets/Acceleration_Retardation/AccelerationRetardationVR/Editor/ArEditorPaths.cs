using System.IO;
using UnityEditor;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>All asset paths used by the editor tools. Everything generated lives under <see cref="Root"/>.</summary>
    public static class ArEditorPaths
    {
        public const string Root = "Assets/Game_Assets/Acceleration_Retardation/AccelerationRetardationVR";
        public const string SourceFolder = "Assets/Game_Assets/Acceleration_Retardation";
        public const string SourceGlb = SourceFolder + "/model.glb";
        public const string SourceGlbMeta = SourceFolder + "/model.glb.meta";
        public const string ScenePath = "Assets/Scenes/Acceleration_Retardation.unity";
        public const string SceneGuid = "96fcc4370f11ecb48ae9fd08e827ab6f";
        public const string SourceGlbGuid = "a165d2db56560b448bc83e46aa110bb1";
        public const string SourceGlbSha256 = "55B8AB2F69CAE383D0E23CEEC1C7CFBCE6A29A822E3764E31323E804B3ABF4E6";

        public const string Generated = Root + "/Art/Generated";
        public const string Materials = Generated + "/Materials";
        public const string Meshes = Generated + "/Meshes";
        public const string SourcePrefabs = Generated + "/SourcePrefabs";
        public const string Fonts = Generated + "/Fonts";
        public const string Textures = Generated + "/Textures";
        public const string AudioGenerated = Root + "/Audio/Generated";
        public const string Data = Root + "/Data";
        public const string PrefabsEnvironment = Root + "/Prefabs/Environment";
        public const string PrefabsInteraction = Root + "/Prefabs/Interaction";
        public const string PrefabsRocket = Root + "/Prefabs/Rocket";
        public const string PrefabsUI = Root + "/Prefabs/UI";
        public const string Settings = Root + "/Settings";
        public const string Documentation = Root + "/Documentation";

        public const string SourceCatalogPrefab = SourcePrefabs + "/ArSourceCatalog.prefab";
        public const string ManifestAsset = Data + "/ArSourceAssetManifest.asset";
        public const string CatalogAsset = Data + "/ArMissionCatalog.asset";
        public const string AccessibilityAsset = Settings + "/ArAccessibilityDefaults.asset";

        public static string AbsoluteProjectRoot
        {
            get { return Path.GetDirectoryName(UnityEngine.Application.dataPath).Replace('\\', '/'); }
        }

        public static string Absolute(string assetPath)
        {
            return AbsoluteProjectRoot + "/" + assetPath;
        }

        /// <summary>Creates every folder along an Assets/... path.</summary>
        public static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
