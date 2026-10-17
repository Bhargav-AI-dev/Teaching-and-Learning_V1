using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>Batch-mode entry points: build twice (idempotence), validate, audit and render editor previews.
    /// Exit code 0 = success, 2 = validation errors, 3 = build failure.</summary>
    public static class UniformMotionBatch
    {
        const string LogFolder = "Logs/UniformMotionVR";

        [MenuItem("Tools/Uniform Motion VR/Validate Scene", false, 2)]
        public static void MenuValidate()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            var info = new StringBuilder();
            UniformMotionProjectValidator.Validate(errors, warnings, info);
            Write("validation.txt", Compose(errors, warnings, info, ""));
            EditorUtility.DisplayDialog("Uniform Motion VR", UniformMotionProjectValidator.Summary + "\n" + string.Join("\n", errors), "OK");
        }

        public static void BatchBuild()
        {
            int code = 0;
            var sb = new StringBuilder();
            try
            {
                if (!UniformMotionSceneBuilder.Build(out string first)) { Write("validation.txt", "BUILD FAILED\n" + first); EditorApplication.Exit(3); return; }
                int countFirst = CountObjects();
                if (!UniformMotionSceneBuilder.Build(out string second)) { Write("validation.txt", "SECOND BUILD FAILED\n" + second); EditorApplication.Exit(3); return; }
                int countSecond = CountObjects();
                sb.AppendLine("build 1 objects under root: " + countFirst + ", build 2: " + countSecond + (countFirst == countSecond ? " (idempotent)" : " (DIFFERENT)"));
                sb.AppendLine(second);
                var errors = new List<string>();
                var warnings = new List<string>();
                var info = new StringBuilder();
                if (countFirst != countSecond) errors.Add("builder is not idempotent");
                UniformMotionProjectValidator.Validate(errors, warnings, info);
                Write("validation.txt", Compose(errors, warnings, info, sb.ToString()));
                RenderEditorPreview();
                code = errors.Count == 0 ? 0 : 2;
            }
            catch (System.Exception e)
            {
                Write("validation.txt", "EXCEPTION\n" + e);
                Debug.LogException(e);
                code = 3;
            }
            EditorApplication.Exit(code);
        }

        public static void BatchValidate()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            var info = new StringBuilder();
            EditorSceneManager.OpenScene(UniformMotionSourceAssetCatalog.ScenePath, OpenSceneMode.Single);
            UniformMotionProjectValidator.Validate(errors, warnings, info);
            Write("validation.txt", Compose(errors, warnings, info, ""));
            EditorApplication.Exit(errors.Count == 0 ? 0 : 2);
        }

        public static void BatchRender()
        {
            EditorSceneManager.OpenScene(UniformMotionSourceAssetCatalog.ScenePath, OpenSceneMode.Single);
            RenderEditorPreview();
            EditorApplication.Exit(0);
        }

        static void RenderEditorPreview()
        {
            Camera main = null;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude)) if (c.CompareTag("MainCamera")) main = c;
            UniformMotionPreviewRenderer.Render(main, "editor_design_view");
        }

        static int CountObjects()
        {
            foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == UniformMotionSceneBuilder.RootName) return go.GetComponentsInChildren<Transform>(true).Length;
            return 0;
        }

        static string Compose(List<string> errors, List<string> warnings, StringBuilder info, string build)
        {
            var sb = new StringBuilder();
            sb.AppendLine("UNIFORM MOTION VR - validation (" + System.DateTime.Now + ")");
            sb.AppendLine(errors.Count == 0 ? "RESULT: PASS" : "RESULT: FAIL");
            foreach (var e in errors) sb.AppendLine("ERROR: " + e);
            foreach (var w in warnings) sb.AppendLine("WARNING: " + w);
            sb.AppendLine(info.ToString());
            sb.AppendLine(build);
            return sb.ToString();
        }

        static void Write(string file, string text)
        {
            Directory.CreateDirectory(LogFolder);
            File.WriteAllText(LogFolder + "/" + file, text);
            Debug.Log("[Uniform Motion VR] " + file + ":\n" + text);
        }
    }
}