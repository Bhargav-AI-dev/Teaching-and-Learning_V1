using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DistanceDisplacement.NumberSmash.Editor
{
    /// <summary>
    /// Developer hook for checking the scene without touching the Editor UI. Every 2 s (only when the Editor is idle, not
    /// compiling and not in Play mode) it looks in Temp/NumberSmashShots/ for:
    ///   rebuild.txt  -> runs Build Scene, writes rebuild_done.txt or error.txt
    ///   validate.txt -> runs Validate Scene, writes validate_result.txt
    ///   request.txt  -> renders the verification PNGs, writes done.txt or error.txt
    ///   refresh.txt  -> AssetDatabase.Refresh (picks up edited scripts; the auto-rebuild then runs after the reload)
    /// The trigger file is deleted first. The user's other open scenes are left as they were.
    /// </summary>
    [InitializeOnLoad]
    static class NSEditorFileTrigger
    {
        const string Dir = "Temp/NumberSmashShots";
        static double next;

        static NSEditorFileTrigger()
        {
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 2.0;
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!Directory.Exists(Dir)) return;
            if (Take("refresh.txt")) { File.WriteAllText(Path.Combine(Dir, "refresh_done.txt"), DateTime.Now.ToString("s")); AssetDatabase.Refresh(); return; }
            if (Take("rebuild.txt")) Run("rebuild_done.txt", () => { NSSceneBuilder.Build(); return "Built " + NSSceneBuilder.ScenePath; });
            else if (Take("validate.txt")) Run("validate_result.txt", Validate);
            else if (Take("request.txt")) Run("done.txt", () => { NSSceneScreenshots.Render(Path.GetFullPath(Dir)); return "Rendered"; });
        }

        static bool Take(string name)
        {
            string p = Path.Combine(Dir, name);
            if (!File.Exists(p)) return false;
            File.Delete(p);
            return true;
        }

        static void Run(string resultFile, Func<string> job)
        {
            File.Delete(Path.Combine(Dir, "error.txt"));
            File.Delete(Path.Combine(Dir, resultFile));
            // never discard the user's unsaved work in another scene
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc.isDirty && sc.path != NSSceneBuilder.ScenePath)
                {
                    File.WriteAllText(Path.Combine(Dir, "error.txt"), "Scene '" + sc.path + "' has unsaved changes; not touching it.");
                    return;
                }
            }
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                string result = job();
                File.WriteAllText(Path.Combine(Dir, resultFile), result + "\n" + DateTime.Now.ToString("s"));
            }
            catch (Exception e)
            {
                File.WriteAllText(Path.Combine(Dir, "error.txt"), e.ToString());
                Debug.LogException(e);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                // reload from disk: drops the render's temporary edits and restores whatever was open before
                bool named = false;
                foreach (var s in setup) if (!string.IsNullOrEmpty(s.path)) named = true;
                if (named) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        static string Validate()
        {
            if (SceneManager.GetActiveScene().path != NSSceneBuilder.ScenePath)
                EditorSceneManager.OpenScene(NSSceneBuilder.ScenePath, OpenSceneMode.Single);
            var report = NSValidation.Run(false);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(report.Summary);
            foreach (var e in report.Errors) sb.AppendLine("ERROR: " + e);
            foreach (var w in report.Warnings) sb.AppendLine("WARN: " + w);
            foreach (var p in report.Passed) sb.AppendLine("ok: " + p);
            return sb.ToString();
        }
    }
}
