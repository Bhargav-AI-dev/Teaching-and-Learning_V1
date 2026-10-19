using UnityEditor;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Every path the editor tools read or write. Source art is only ever read.</summary>
    public static class EomEditorPaths
    {
        public const string SourceArt = "Assets/Game_Assets/Equations_of_Motion";
        public const string Root = SourceArt + "/EquationsOfMotionVR";
        public const string ScenePath = "Assets/Scenes/Equations_of_Motion.unity";
        public const string SceneGuid = "3ed529c7c81f4024cb7ea328a3ece69e";

        public const string BlasterGlb = SourceArt + "/blaster_concept.glb";
        public const string CubesGlb = SourceArt + "/colored_cubes.glb";
        public const string RoomGlb = SourceArt + "/low_poly-_sci-fi_room_laboratory_free_download.glb";
        public const string LabFbx = SourceArt + "/low-poly-laboratory-assets/source/LowPolyLabAssets.fbx";
        public const string InteriorFbx = SourceArt + "/sci-fi-interior-pack-lowpoly/source/_CombinedAssets_DisplayPack.fbx";
        public const string InteriorTextures = SourceArt + "/sci-fi-interior-pack-lowpoly/textures";

        public const string Generated = Root + "/Generated";
        public const string Meshes = Generated + "/Meshes";
        public const string Textures = Generated + "/Textures";
        public const string Materials = Generated + "/Materials";
        public const string SourcePrefabs = Generated + "/SourcePrefabs";
        public const string Fonts = Generated + "/Fonts";
        public const string Config = Root + "/Config";
        public const string Prefabs = Root + "/Prefabs";
        public const string Documentation = Root + "/Documentation";
        public const string Settings = Root + "/Settings";

        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            int cut = path.LastIndexOf('/');
            string parent = path.Substring(0, cut);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(cut + 1));
        }
    }
}