using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>Idempotent editor menu: Tools/Teaching &amp; Learning/Acceleration/...</summary>
    public static class ArAccelerationBuildMenu
    {
        const string Root = "Tools/Teaching & Learning/Acceleration/";

        [MenuItem(Root + "01 Import Source GLB")]
        public static void MenuImport() { ImportSource(); }

        [MenuItem(Root + "02 Build Data and Prefabs")]
        public static void MenuData() { BuildDataAndPrefabs(); }

        [MenuItem(Root + "03 Build Scene")]
        public static void MenuScene() { BuildScene(); }

        [MenuItem(Root + "04 Validate")]
        public static void MenuValidate() { Validate(false); }

        [MenuItem(Root + "Build All")]
        public static void MenuBuildAll() { BuildAll(false); }

        public static bool ImportSource()
        {
            var r = ArGlbImportPipeline.Import();
            Debug.Log("[Acceleration] source imported: " + r.Stats.Renderers + " renderers, " + r.Stats.Triangles + " triangles, " + r.Stats.Materials + " materials");
            return r.SourceUnchanged;
        }

        public static bool BuildDataAndPrefabs()
        {
            ArMaterialLibraryBuilder.ResetCache();
            ArEditorPaths.EnsureFolder(ArEditorPaths.Root + "/Audio/Generated");     // audio is synthesised at run time; the folder is kept for the documented structure
            ArEditorPaths.EnsureFolder(ArEditorPaths.Documentation);
            var manifest = AssetDatabase.LoadAssetAtPath<ArSourceAssetManifestData>(ArEditorPaths.ManifestAsset);
            var data = ArMissionDataFactory.Build();
            ArMaterialLibraryBuilder.Font();
            ArRocketPrefabAssembler.BuildLaunchRocket(manifest);
            ArRocketPrefabAssembler.BuildLandingRocket(manifest);
            ArLaunchSiteOptimizer.Build(manifest);
            ArConsolePrefabBuilder.Build();
            ArWorldUiPrefabBuilder.Build();
            ArFreePlayUiBuilder.Build();
            ArExplosionFxBuilder.Build();
            ArProceduralPrefabBuilder.BuildBackdrop();
            ArProceduralPrefabBuilder.BuildLandingField(manifest);
            ArProceduralPrefabBuilder.BuildBunker(ArProceduralPrefabBuilder.LaunchBunkerPrefab, "LaunchBunker", ArProceduralPrefabBuilder.LaunchSeatFloor.y, 13f, 9f);
            ArProceduralPrefabBuilder.BuildBunker(ArProceduralPrefabBuilder.LandingBunkerPrefab, "LandingBunker", ArProceduralPrefabBuilder.LandingSeatFloor.y, 13f, 9f);
            ArProceduralPrefabBuilder.BuildLaunchFx();
            ArProceduralPrefabBuilder.BuildLandingFx();
            if (manifest != null) EditorUtility.SetDirty(manifest);
            AssetDatabase.SaveAssets();
            return data.AllValid;
        }

        public static bool BuildScene()
        {
            var info = ArAccelerationRetardationSceneBuilder.Build();
            Debug.Log("[Acceleration] scene built: " + info.Objects + " objects");
            return info.Ok;
        }

        public static bool Validate(bool batch)
        {
            var r = ArAccelerationRetardationValidator.Run();
            string path = ArValidationReportWriter.Write(r);
            Debug.Log("[Acceleration] validation " + (r.Ok ? "PASS" : "FAIL") + ": " + r.Passed.Count + " passed, " + r.Failed.Count + " failed. Report: " + path);
            foreach (var f in r.Failed) Debug.LogWarning("[Acceleration] validator: " + f);
            return r.Ok;
        }

        public static bool BuildAll(bool batch)
        {
            bool ok = ImportSource();
            ok &= BuildDataAndPrefabs();
            ok &= BuildScene();
            ok &= Validate(batch);
            return ok;
        }
    }
}
