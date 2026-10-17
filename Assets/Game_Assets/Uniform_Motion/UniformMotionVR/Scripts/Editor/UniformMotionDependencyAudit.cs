using System.Collections.Generic;
using System.Text;
using UnityEditor;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>Lists every asset the scene depends on and flags anything outside Packages, the uploaded source folder,
    /// the new feature folder and the TextMesh Pro essential resources (installed package infrastructure).</summary>
    public static class UniformMotionDependencyAudit
    {
        public sealed class Result
        {
            public readonly List<string> outside = new List<string>();
            public readonly List<string> source = new List<string>();
            public readonly List<string> feature = new List<string>();
            public readonly List<string> infrastructure = new List<string>();
            public int total;
        }

        public static Result Run()
        {
            var r = new Result();
            string scene = UniformMotionSourceAssetCatalog.ScenePath;
            foreach (var d in AssetDatabase.GetDependencies(scene, true))
            {
                if (d == scene) continue;
                r.total++;
                if (d.StartsWith("Packages/")) r.infrastructure.Add(d);
                else if (d.StartsWith("Assets/TextMesh Pro/")) r.infrastructure.Add(d);
                else if (UniformMotionSourceAssetCatalog.IsFeatureAsset(d)) r.feature.Add(d);
                else if (UniformMotionSourceAssetCatalog.IsSourceAsset(d)) r.source.Add(d);
                else r.outside.Add(d);
            }
            return r;
        }

        public static string Describe(Result r)
        {
            var sb = new StringBuilder();
            sb.AppendLine("dependencies: " + r.total + " (feature " + r.feature.Count + ", supplied source " + r.source.Count + ", package/TMP infrastructure " + r.infrastructure.Count + ", OUTSIDE " + r.outside.Count + ")");
            foreach (var s in r.source) sb.AppendLine("  source: " + s);
            foreach (var s in r.infrastructure) if (s.StartsWith("Assets/")) sb.AppendLine("  TMP infrastructure: " + s);
            foreach (var s in r.outside) sb.AppendLine("  OUTSIDE: " + s);
            return sb.ToString();
        }
    }
}