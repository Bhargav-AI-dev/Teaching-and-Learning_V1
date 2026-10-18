using System;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>Static batch-mode entry points (Unity -batchmode -executeMethod ...).</summary>
    public static class ArBatchEntry
    {
        static void Finish(bool ok)
        {
            Debug.Log("[Acceleration] batch " + (ok ? "OK" : "FAILED"));
            EditorApplication.Exit(ok ? 0 : 2);
        }

        public static void BatchImport()
        {
            bool ok = false;
            try
            {
                var r = ArGlbImportPipeline.Import();
                Debug.Log("[Acceleration] import: nodes " + r.Stats.Nodes + " meshes " + r.Stats.Meshes + " materials " + r.Stats.Materials
                    + " renderers " + r.Stats.Renderers + " triangles " + r.Stats.Triangles + " scene " + r.Stats.SceneIndex + " missing=" + r.Stats.SceneIndexWasMissing
                    + " unchanged=" + r.SourceUnchanged);
                ok = true;
            }
            catch (Exception e) { Debug.LogError("[Acceleration] import failed: " + e); }
            Finish(ok);
        }

        public static void BatchDataAndPreviews()
        {
            bool ok = false;
            try
            {
                ok = ArAccelerationBuildMenu.BuildDataAndPrefabs();
                ArPreviewRenderer.BatchPrefabPreviews();
            }
            catch (Exception e) { Debug.LogError("[Acceleration] data/preview failed: " + e); }
            Finish(ok);
        }

        public static void BatchQuick()
        {
            bool ok = false;
            try { ok = ArAccelerationBuildMenu.BuildDataAndPrefabs(); ok &= ArAccelerationBuildMenu.BuildScene(); }
            catch (Exception e) { Debug.LogError("[Acceleration] quick build failed: " + e); }
            Finish(ok);
        }

        public static void BatchBuild()
        {
            bool ok = false;
            try { ok = ArAccelerationBuildMenu.BuildAll(true); }
            catch (Exception e) { Debug.LogError("[Acceleration] build failed: " + e); }
            Finish(ok);
        }

        public static void BatchValidate()
        {
            bool ok = false;
            try { ok = ArAccelerationBuildMenu.Validate(true); }
            catch (Exception e) { Debug.LogError("[Acceleration] validate failed: " + e); }
            Finish(ok);
        }
    }
}
