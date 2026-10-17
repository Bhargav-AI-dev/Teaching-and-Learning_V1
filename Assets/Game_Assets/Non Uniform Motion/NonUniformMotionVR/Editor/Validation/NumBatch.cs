using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Batch-mode entry points (exit 0 = success, 2 = validation errors, 3 = exception).</summary>
    public static class NumBatch
    {
        public static void Write(string file, string text)
        {
            Directory.CreateDirectory(NumEditorPaths.ReportFolder);
            File.WriteAllText(NumEditorPaths.ReportFolder + "/" + file, text);
        }

        /// <summary>Builds the scene twice (idempotence), validates, writes the report and renders previews.</summary>
        public static void BatchBuild()
        {
            int code = 0;
            var sb = new StringBuilder();
            try
            {
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-numImport") >= 0) { NumGlbImportMenu.ImportAll(out string rep); sb.AppendLine(rep); }
                if (!NumSceneBuilder.Build(out string first)) { sb.AppendLine("BUILD FAILED").AppendLine(first); Write("build.txt", sb.ToString()); EditorApplication.Exit(3); return; }
                int n1 = CountObjects();
                if (!NumSceneBuilder.Build(out string second)) { sb.AppendLine("SECOND BUILD FAILED").AppendLine(second); Write("build.txt", sb.ToString()); EditorApplication.Exit(3); return; }
                int n2 = CountObjects();
                sb.AppendLine(second);
                sb.AppendLine($"objects under root: build 1 = {n1}, build 2 = {n2} {(n1 == n2 ? "(idempotent)" : "(DIFFERENT)")}");
                var r = NumContentValidator.Validate();
                if (n1 != n2) r.errors.Add("scene builder is not idempotent");
                NumValidationReportWriter.Write(r);
                sb.AppendLine(r.errors.Count == 0 ? "VALIDATION PASS" : "VALIDATION FAIL:\n" + string.Join("\n", r.errors));
                NumRenders.RenderAll();
                code = r.errors.Count == 0 ? 0 : 2;
            }
            catch (System.Exception ex) { sb.AppendLine("EXCEPTION " + ex); code = 3; }
            Write("build.txt", sb.ToString());
            Debug.Log(sb.ToString());
            EditorApplication.Exit(code);
        }

        static int CountObjects()
        {
            foreach (var go in UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == NumSceneBuilder.RootName) return go.GetComponentsInChildren<Transform>(true).Length;
            return 0;
        }

        /// <summary>Validation only (after tests) - rewrites the report with the test results.</summary>
        public static void BatchValidate()
        {
            var r = NumContentValidator.Validate();
            NumValidationReportWriter.Write(r);
            Write("validate.txt", r.errors.Count == 0 ? "VALIDATION PASS" : "VALIDATION FAIL:\n" + string.Join("\n", r.errors));
            EditorApplication.Exit(r.errors.Count == 0 ? 0 : 2);
        }

        /// <summary>One build + renders (fast layout iteration).</summary>
        public static void BatchQuick()
        {
            int code = 0;
            try { if (!NumSceneBuilder.Build(out string rep)) code = 3; Write("quick.txt", rep); NumRenders.RenderAll(); }
            catch (System.Exception ex) { Write("quick.txt", "EXCEPTION " + ex); code = 3; }
            EditorApplication.Exit(code);
        }

        /// <summary>Import the GLBs, build a temporary path and tune the variants (no scene changes).</summary>
        public static void BatchPrep()
        {
            int code = 0;
            var sb = new StringBuilder();
            try
            {
                bool skipImport = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-numSkipImport") >= 0;
                if (!skipImport)
                {
                    bool ok = NumGlbImportMenu.ImportAll(out string rep);
                    sb.AppendLine("== GLB import ==").AppendLine(rep);
                    if (!ok) code = 2;
                }
                var go = new GameObject("NUM_TempPath");
                var path = go.AddComponent<NumTrackPath>();
                path.knots = NumCourseDesign.Knots();
                path.Rebuild();
                path.sections = NumCourseDesign.Sections(path);
                var p1 = new GameObject("NUM_TempL1").AddComponent<NumTrackPath>(); p1.closed = false; p1.knots = NumCourseDesign.Level1Knots(); p1.Rebuild(); p1.sections = NumCourseDesign.Level1Sections(p1);
                var p3 = new GameObject("NUM_TempL3").AddComponent<NumTrackPath>(); p3.closed = false; p3.knots = NumCourseDesign.Level3Knots(); p3.Rebuild(); p3.sections = NumCourseDesign.Level3Sections(p3);
                sb.AppendLine("== Variants ==");
                NumMaterialLibraryBuilder.ResetCache();
                var cfg = NumConfigAssetBuilder.BuildAll(path, p1, p3, sb);
                string e = cfg.Validate();
                sb.AppendLine("config: " + (e ?? "OK"));
                foreach (var l in cfg.levels) foreach (var v in l.variants) if (!v.validated) code = 2;
                Object.DestroyImmediate(go);
            }
            catch (System.Exception ex) { sb.AppendLine("EXCEPTION " + ex); code = 3; }
            Write("prep.txt", sb.ToString());
            Debug.Log(sb.ToString());
            EditorApplication.Exit(code);
        }
    }
}