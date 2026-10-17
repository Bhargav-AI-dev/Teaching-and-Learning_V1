using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Writes the validation report (Markdown) to Documentation/ValidationReport.md and Logs.</summary>
    public static class NumValidationReportWriter
    {
        public static string Write(NumContentValidator.Result r)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Non-Uniform Motion VR - validation report");
            sb.AppendLine();
            sb.AppendLine("Generated " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine();
            sb.AppendLine(r.errors.Count == 0 ? "**RESULT: PASS**" : $"**RESULT: FAIL ({r.errors.Count} errors)**");
            sb.AppendLine();
            foreach (var e in r.errors) sb.AppendLine("- ERROR: " + e);
            foreach (var w in r.warnings) sb.AppendLine("- WARNING: " + w);
            foreach (var (title, body) in r.sections)
            {
                sb.AppendLine();
                sb.AppendLine("## " + title);
                sb.AppendLine();
                if (body.Contains("|---|")) sb.AppendLine(body);
                else { sb.AppendLine("```"); sb.AppendLine(body.TrimEnd()); sb.AppendLine("```"); }
            }
            NumEditorPaths.EnsureFolder(NumEditorPaths.Documentation);
            string path = NumEditorPaths.Documentation + "/ValidationReport.md";
            File.WriteAllText(path, sb.ToString());
            Directory.CreateDirectory(NumEditorPaths.ReportFolder);
            File.WriteAllText(NumEditorPaths.ReportFolder + "/validation.md", sb.ToString());
            AssetDatabase.ImportAsset(path);
            return path;
        }
    }
}