using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>
    /// Writes Documentation/ValidationReport.md. Test results, hash comparisons and the headset checklist are passed in by the
    /// batch command line (-arEditXml, -arPlayXml, -arHashBefore, -arHashAfter, -arBuildSettings, -arNotes), so the report only states what was actually run.
    /// </summary>
    public static class ArValidationReportWriter
    {
        public const string FileName = "ValidationReport.md";

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-" + name) return a[i + 1];
            return null;
        }

        sealed class TestSummary { public int Total, Passed, Failed, Skipped; public string Result = "not run"; public List<string> Names = new List<string>(); public List<string> FailedNames = new List<string>(); }

        static TestSummary ReadXml(string path)
        {
            var s = new TestSummary();
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return s;
            var doc = new XmlDocument();
            doc.Load(path);
            var run = doc.SelectSingleNode("/test-run");
            if (run == null) return s;
            s.Total = int.Parse(run.Attributes["total"].Value); s.Passed = int.Parse(run.Attributes["passed"].Value);
            s.Failed = int.Parse(run.Attributes["failed"].Value); s.Skipped = int.Parse(run.Attributes["skipped"].Value);
            s.Result = run.Attributes["result"].Value;
            foreach (XmlNode n in doc.SelectNodes("//test-case"))
            {
                string name = n.Attributes["fullname"].Value;
                s.Names.Add(name + " : " + n.Attributes["result"].Value);
                if (n.Attributes["result"].Value == "Failed") s.FailedNames.Add(name);
            }
            return s;
        }

        static string ReadText(string path) { return !string.IsNullOrEmpty(path) && File.Exists(path) ? File.ReadAllText(path).Trim() : "(not provided)"; }

        static string PackageVersion(string name)
        {
            string lockPath = ArEditorPaths.AbsoluteProjectRoot + "/Packages/packages-lock.json";
            if (!File.Exists(lockPath)) return "?";
            string t = File.ReadAllText(lockPath);
            int i = t.IndexOf("\"" + name + "\"", StringComparison.Ordinal);
            if (i < 0) return "?";
            int v = t.IndexOf("\"version\"", i, StringComparison.Ordinal);
            if (v < 0) return "?";
            int q1 = t.IndexOf('"', v + 9); q1 = t.IndexOf('"', q1 + 1);
            int q2 = t.IndexOf('"', q1 + 1);
            return t.Substring(q1 + 1, q2 - q1 - 1);
        }

        public static string Write(ArAccelerationRetardationValidator.Report r)
        {
            ArEditorPaths.EnsureFolder(ArEditorPaths.Documentation);
            var sb = new StringBuilder();
            string edit = Arg("arEditXml"), play = Arg("arPlayXml");
            var et = ReadXml(edit); var pt = ReadXml(play);
            sb.AppendLine("# Acceleration & Retardation - Rocket Launch: validation report");
            sb.AppendLine();
            sb.AppendLine("Generated " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " by `ArValidationReportWriter`. Only checks that were actually run are reported as passed.");
            sb.AppendLine();
            sb.AppendLine("## Overall result");
            sb.AppendLine();
            sb.AppendLine("Content validator: **" + (r.Ok ? "PASS" : "FAIL") + "** (" + r.Passed.Count + " checks passed, " + r.Failed.Count + " failed).");
            sb.AppendLine();
            sb.AppendLine("## Versions");
            sb.AppendLine();
            sb.AppendLine("- Unity " + Application.unityVersion);
            foreach (var p in new[] { "com.unity.render-pipelines.universal", "com.unity.inputsystem", "com.unity.xr.interaction.toolkit", "com.unity.xr.openxr", "com.unity.xr.management", "com.unity.xr.core-utils", "com.unity.xr.hands", "com.unity.ugui" })
                sb.AppendLine("- " + p + " " + PackageVersion(p));
            sb.AppendLine();
            sb.AppendLine("## Target scene");
            sb.AppendLine();
            sb.AppendLine("- Path `" + ArEditorPaths.ScenePath + "`, GUID `" + AssetDatabase.AssetPathToGUID(ArEditorPaths.ScenePath) + "` (expected `" + ArEditorPaths.SceneGuid + "`).");
            sb.AppendLine("- Scene objects under AccelerationRetardation_Root: " + r.SceneObjects + ".");
            sb.AppendLine("- Enabled cameras: " + r.Cameras + ", AudioListeners: " + r.AudioListeners + ", EventSystems: " + r.EventSystems + ", missing scripts: " + r.MissingScripts + ", missing references: " + r.MissingReferences + ".");
            sb.AppendLine();
            sb.AppendLine("## Source asset");
            sb.AppendLine();
            var manifest = AssetDatabase.LoadAssetAtPath<ArSourceAssetManifestData>(ArEditorPaths.ManifestAsset);
            sb.AppendLine("- Path `" + ArEditorPaths.SourceGlb + "`");
            if (manifest != null)
            {
                sb.AppendLine("- Bytes " + manifest.byteLength + ", generator `" + manifest.generator + "`, glTF " + manifest.gltfVersion + ", SHA-256 `" + manifest.sha256 + "`.");
                sb.AppendLine("- Default scene property missing: " + manifest.sceneIndexWasMissing + " (scene index " + manifest.sceneIndexUsed + " used).");
                sb.AppendLine("- Nodes " + manifest.nodeCount + ", meshes " + manifest.meshCount + ", materials " + manifest.materialCount + ", source renderers " + manifest.sourceRendererCount + ", unique-mesh triangles " + manifest.sourceTriangleCount + ".");
                sb.AppendLine("- " + manifest.rightsNote);
            }
            sb.AppendLine("- SHA-256 after the build: `" + r.SourceHashAfter + "`; model.glb.meta SHA-256: `" + r.SourceMetaHash + "`.");
            sb.AppendLine();
            sb.AppendLine("## Optimisation and performance figures");
            sb.AppendLine();
            sb.AppendLine("- Active renderers (launch state): " + r.ActiveRenderers + " (source catalogue: " + (manifest != null ? manifest.sourceRendererCount : 0) + ").");
            sb.AppendLine("- Materials: " + r.MaterialCount + ". Estimated triangles in view-state geometry: " + r.EstimatedTriangles + ".");
            sb.AppendLine("- Active lights: " + r.ActiveLights + ". Maximum active particles (sum of system limits): " + r.MaxParticles + ". Canvases: " + r.Canvases + ".");
            foreach (var i in r.Info) sb.AppendLine("- " + i);
            sb.AppendLine();
            sb.AppendLine("## Mission variants (simulated with the production solver and evaluators)");
            sb.AppendLine();
            sb.AppendLine("| Variant | Answer (m/s) | Target height / start (m) | Height at the end (m) | Only the answer succeeds | Competent run |");
            sb.AppendLine("|---|---:|---:|---:|---|---|");
            foreach (var v in r.Variants)
                sb.AppendLine("| " + v.Id + " | " + v.Answer.ToString("0.#") + " | " + v.TargetHeight.ToString("0.###") + " | " + v.FinalHeight.ToString("0.###")
                    + " | " + (v.OnlyAnswerSucceeds ? "yes" : "NO") + " | " + (v.Reachable ? "success" : "FAIL") + (v.ContactSpeed > 0 ? " (touchdown " + v.ContactSpeed.ToString("0.00") + " m/s, offset " + Math.Abs(v.ContactOffset).ToString("0.00") + " m, tilt " + v.ContactTilt.ToString("0.0") + " deg)" : string.Empty) + " |");
            sb.AppendLine();
            sb.AppendLine("## Validator checks");
            sb.AppendLine();
            foreach (var p in r.Passed) sb.AppendLine("- PASS " + p);
            foreach (var f in r.Failed) sb.AppendLine("- **FAIL** " + f);
            sb.AppendLine();
            sb.AppendLine("## Tests");
            sb.AppendLine();
            sb.AppendLine("- EditMode: " + et.Result + " - total " + et.Total + ", passed " + et.Passed + ", failed " + et.Failed + ", skipped " + et.Skipped + ".");
            sb.AppendLine("- PlayMode: " + pt.Result + " - total " + pt.Total + ", passed " + pt.Passed + ", failed " + pt.Failed + ", skipped " + pt.Skipped + ".");
            foreach (var f in et.FailedNames) sb.AppendLine("  - failed (EditMode): " + f);
            foreach (var f in pt.FailedNames) sb.AppendLine("  - failed (PlayMode): " + f);
            sb.AppendLine();
            sb.AppendLine("<details><summary>Test list</summary>");
            sb.AppendLine();
            foreach (var n in et.Names) sb.AppendLine("- EditMode " + n);
            foreach (var n in pt.Names) sb.AppendLine("- PlayMode " + n);
            sb.AppendLine();
            sb.AppendLine("</details>");
            sb.AppendLine();
            sb.AppendLine("## Protected-file hash comparison");
            sb.AppendLine();
            sb.AppendLine("```");
            sb.AppendLine(ReadText(Arg("arHashAfter")));
            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("## Build Settings");
            sb.AppendLine();
            sb.AppendLine(ReadText(Arg("arBuildSettings")));
            sb.AppendLine();
            sb.AppendLine("## Desktop fallback and XR");
            sb.AppendLine();
            sb.AppendLine("- Desktop fallback (keyboard and mouse) paths are exercised by the PlayMode tests listed above (same abstract commands as XR through ArControlInputRouter).");
            sb.AppendLine("- XR bindings are created in code (no sample assets); pointer, grip and thumbstick handling is covered by pointer-state unit tests. No headset was available in this build environment.");
            sb.AppendLine("- Checks still requiring the target headset: controller pose tracking and the direct-grab feel of the levers, haptic strength, comfort of the 4 m panels, seated and standing recentre, single-pass instanced stereo performance (72/90 FPS) on the target device.");
            sb.AppendLine();
            sb.AppendLine("## Next-topic gateway");
            sb.AppendLine();
            foreach (var i in r.Info) if (i.StartsWith("next-topic")) sb.AppendLine("- " + i);
            sb.AppendLine("- No next scene is configured in this repository; configure `ArNextTopicGateway.nextTopicSceneName` (and add that scene to Build Settings) to chain a topic. Until then a 3/3 result invokes the completion event and shows TOPIC COMPLETE.");
            sb.AppendLine();
            sb.AppendLine("## Created files");
            sb.AppendLine();
            sb.AppendLine(CreatedFiles());
            string notes = ReadText(Arg("arNotes"));
            if (notes != "(not provided)") { sb.AppendLine(); sb.AppendLine("## Notes"); sb.AppendLine(); sb.AppendLine(notes); }

            string path = ArEditorPaths.Absolute(ArEditorPaths.Documentation + "/" + FileName);
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(ArEditorPaths.Documentation + "/" + FileName);
            return path;
        }

        static string CreatedFiles()
        {
            var sb = new StringBuilder();
            string rootAbs = ArEditorPaths.Absolute(ArEditorPaths.Root);
            var groups = new SortedDictionary<string, List<string>>();
            foreach (var f in Directory.GetFiles(rootAbs, "*", SearchOption.AllDirectories))
            {
                if (f.EndsWith(".meta")) continue;
                string rel = f.Replace('\\', '/').Substring(rootAbs.Length + 1);
                string dir = rel.Contains("/") ? rel.Substring(0, rel.LastIndexOf('/')) : ".";
                List<string> l;
                if (!groups.TryGetValue(dir, out l)) { l = new List<string>(); groups[dir] = l; }
                l.Add(Path.GetFileName(f));
            }
            int total = 0;
            foreach (var kv in groups)
            {
                total += kv.Value.Count;
                bool bulk = kv.Value.Count > 30 || kv.Key.StartsWith("Art/Generated/Meshes");
                sb.AppendLine("- `" + kv.Key + "` (" + kv.Value.Count + " files)" + (bulk ? string.Empty : ": " + string.Join(", ", kv.Value.ToArray())));
            }
            sb.Insert(0, "Total " + total + " files (excluding .meta) under `" + ArEditorPaths.Root + "`:\n\n");
            sb.AppendLine();
            sb.AppendLine("Generated prefabs:");
            foreach (var f in Directory.GetFiles(rootAbs, "*.prefab", SearchOption.AllDirectories)) sb.AppendLine("- `" + f.Replace('\\', '/').Substring(rootAbs.Length + 1) + "`");
            return sb.ToString();
        }
    }
}
