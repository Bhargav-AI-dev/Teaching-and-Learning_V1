using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Tools/Teaching &amp; Learning/Equations of Motion menu.</summary>
    public static class EomBuildMenu
    {
        const string Root = "Tools/Teaching & Learning/Equations of Motion/";

        [MenuItem(Root + "1 Import Allowed Models", false, 1)]
        public static void ImportModels()
        {
            EomEditorKit.ResetCache();
            EomEditorPaths.EnsureFolder(EomEditorPaths.Documentation);
            EomPrefabBuilder.ImportAllowedModels();
            EomPrefabBuilder.BuildFbxPrefabs();
        }

        [MenuItem(Root + "2 Build Data and Prefabs", false, 2)]
        public static void BuildData() { EomContentDataBuilder.Build(false); }

        [MenuItem(Root + "2b Rebuild Data (discard config edits)", false, 3)]
        public static void RebuildData() { EomContentDataBuilder.Build(true); }

        [MenuItem(Root + "3 Build Scene", false, 4)]
        public static void BuildScene()
        {
            var cfg = EomContentDataBuilder.Build(false);
            EomSceneBuilder.Build(cfg);
        }

        [MenuItem(Root + "4 Validate", false, 5)]
        public static bool Validate()
        {
            var r = EomContentValidator.Run(true);
            var path = EomValidationReportWriter.Write(r, null);
            Debug.Log("[Eom] validation " + (r.Ok ? "PASS" : "FAIL") + " " + r.Pass + "/" + r.Fail + " -> " + path);
            foreach (var l in r.Lines) if (l.StartsWith("FAIL")) Debug.LogWarning("[Eom] " + l);
            return r.Ok;
        }

        [MenuItem(Root + "Build All", false, 20)]
        public static void BuildAll()
        {
            ImportModels();
            BuildScene();
            Validate();
        }
    }
}