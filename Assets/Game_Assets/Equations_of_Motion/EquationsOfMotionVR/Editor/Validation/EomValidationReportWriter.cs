using System.IO;
using System.Text;
using UnityEditor;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Writes the machine-generated part of the validation report (Logs/Eom/validation.txt and Documentation/ValidatorOutput.md).</summary>
    public static class EomValidationReportWriter
    {
        public static string Write(EomContentValidator.Result r, string extra)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Validator output");
            sb.AppendLine();
            sb.AppendLine("Result: " + (r.Ok ? "PASS" : "FAIL") + " (" + r.Pass + " passed, " + r.Fail + " failed)");
            sb.AppendLine();
            sb.AppendLine("```");
            foreach (var l in r.Lines) sb.AppendLine(l);
            sb.AppendLine("```");
            if (!string.IsNullOrEmpty(extra)) { sb.AppendLine(); sb.AppendLine(extra); }
            Directory.CreateDirectory("Logs/Eom");
            File.WriteAllText("Logs/Eom/validation.txt", sb.ToString());
            EomEditorPaths.EnsureFolder(EomEditorPaths.Documentation);
            string path = EomEditorPaths.Documentation + "/ValidatorOutput.md";
            File.WriteAllText(path, sb.ToString());
            AssetDatabase.ImportAsset(path);
            return path;
        }
    }
}