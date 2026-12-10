using System.IO;
using UnityEditor;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Every path the Sky Bridge editor tools write to. Nothing outside the feature folder and the target
    /// scene is created or changed.</summary>
    public static class SkyBridgeEditorPaths
    {
        public const string Root = "Assets/Game_Assets/Non Uniform Motion/SkyBridgeVR";
        public const string Scene = "Assets/Scenes/Non_Unifrom_Motion.unity";
        public const string Data = Root + "/Data";
        public const string Levels = Data + "/Levels";
        public const string Variants = Data + "/Variants";
        public const string Questions = Data + "/Questions";
        public const string SettingsDir = Data + "/Settings";
        public const string Generated = Root + "/Generated";
        public const string Materials = Generated + "/Materials";
        public const string Meshes = Generated + "/Meshes";
        public const string Textures = Generated + "/Textures";
        public const string Reports = Generated + "/ImportReports";
        public const string ThirdParty = Root + "/ThirdParty";
        public const string InputActions = Root + "/Input/SkyBridge.inputactions";
        public const string RootObject = "SkyBridge_Root";

        public static void Ensure(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            Ensure(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
