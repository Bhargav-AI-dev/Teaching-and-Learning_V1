using System;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Static batch-mode entry points (Unity -batchmode -executeMethod ...).</summary>
    public static class EomBatchEntry
    {
        static void Finish(bool ok)
        {
            Debug.Log("[Eom] batch " + (ok ? "OK" : "FAILED"));
            EditorApplication.Exit(ok ? 0 : 2);
        }

        public static void ImportAndPreview()
        {
            bool ok = false;
            try
            {
                EomEditorKit.ResetCache();
                EomEditorPaths.EnsureFolder(EomEditorPaths.Documentation);
                EomPrefabBuilder.ImportAllowedModels();
                EomPrefabBuilder.BuildFbxPrefabs();
                EomPreviewRenderer.Prefabs(EomPrefabBuilder.BlasterPrefab, EomPrefabBuilder.RoomPrefab,
                    EomPrefabBuilder.PrefabsEnv + "/Eom_DeckTiles.prefab", EomPrefabBuilder.PrefabsEnv + "/Eom_Doorway.prefab", EomPrefabBuilder.PrefabsEnv + "/Eom_Doors.prefab",
                    EomPrefabBuilder.PrefabsEnv + "/Eom_Walls.prefab", EomPrefabBuilder.PrefabsEnv + "/Eom_Crates.prefab", EomPrefabBuilder.PrefabsEnv + "/Eom_SlidingWindow.prefab",
                    EomPrefabBuilder.PrefabsEnv + "/Eom_LabDesk.prefab", EomPrefabBuilder.PrefabsEnv + "/Eom_LabStool.prefab", EomPrefabBuilder.PrefabsEnv + "/Eom_LabComputer.prefab",
                    EomPrefabBuilder.PrefabsEnv + "/Eom_LabGlassware.prefab", EomPrefabBuilder.PrefabsEnv + "/Eom_LabFridge.prefab");
                EomPreviewRenderer.CubeMeshes();
                ok = true;
            }
            catch (Exception e) { Debug.LogError("[Eom] import failed: " + e); }
            Finish(ok);
        }

        public static void BuildAll()
        {
            bool ok = false;
            try { EomBuildMenu.ImportModels(); EomBuildMenu.BuildScene(); ok = EomBuildMenu.Validate(); EomScenePreviews.Render(); }
            catch (Exception e) { Debug.LogError("[Eom] build failed: " + e); }
            Finish(ok);
        }

        public static void SceneOnly()
        {
            bool ok = false;
            try { EomBuildMenu.BuildScene(); ok = EomBuildMenu.Validate(); EomScenePreviews.Render(); }
            catch (Exception e) { Debug.LogError("[Eom] scene build failed: " + e); }
            Finish(ok);
        }

        public static void ValidateOnly()
        {
            bool ok = false;
            try { ok = EomBuildMenu.Validate(); }
            catch (Exception e) { Debug.LogError("[Eom] validate failed: " + e); }
            Finish(ok);
        }

        public static void PreviewsOnly() { bool ok = false; try { EomScenePreviews.Render(); ok = true; } catch (Exception e) { Debug.LogError("[Eom] previews failed: " + e); } Finish(ok); }

        public static void Ping() { Debug.Log("[Eom] compile ping"); Finish(true); }
    }
}