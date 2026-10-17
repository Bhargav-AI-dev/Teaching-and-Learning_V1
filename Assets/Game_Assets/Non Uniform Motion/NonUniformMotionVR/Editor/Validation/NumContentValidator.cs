using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Menu step 3: validates the built scene and data. Warnings that undermine science, isolation or
    /// buildability are reported as errors.</summary>
    public static class NumContentValidator
    {
        [MenuItem("Tools/Teaching & Learning/Non-Uniform Motion/3 Validate Content", false, 3)]
        public static void MenuValidate()
        {
            var r = Validate();
            string path = NumValidationReportWriter.Write(r);
            EditorUtility.DisplayDialog("Non-Uniform Motion", (r.errors.Count == 0 ? "PASS" : "FAIL: " + r.errors.Count + " errors") + "\nReport: " + path, "OK");
        }

        public sealed class Result
        {
            public readonly List<string> errors = new List<string>();
            public readonly List<string> warnings = new List<string>();
            public readonly List<(string title, string body)> sections = new List<(string, string)>();
            public void Section(string title, string body) { sections.Add((title, body)); }
        }

        static readonly string[] AllowedDependencyPrefixes =
        {
            "Packages/", NumEditorPaths.Root + "/", "Assets/TextMesh Pro/", NumEditorPaths.ScenePath
        };

        public static Result Validate()
        {
            var r = new Result();
            if (EditorSceneManager.GetActiveScene().path != NumEditorPaths.ScenePath) EditorSceneManager.OpenScene(NumEditorPaths.ScenePath, OpenSceneMode.Single);
            var scene = EditorSceneManager.GetActiveScene();

            // versions
            var sb = new StringBuilder();
            sb.AppendLine("Unity " + Application.unityVersion);
            foreach (var p in UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages())
                if (p.name.Contains("render-pipelines.universal") || p.name.Contains("inputsystem") || p.name.Contains("xr.interaction") || p.name.Contains("xr.openxr") || p.name.Contains("xr.hands") || p.name == "com.unity.ugui" || p.name.Contains("test-framework") || p.name.Contains("xr.core-utils"))
                    sb.AppendLine($"{p.name} {p.version}");
            r.Section("Versions", sb.ToString());

            // scene
            string guid = AssetDatabase.AssetPathToGUID(NumEditorPaths.ScenePath);
            r.Section("Scene", $"{NumEditorPaths.ScenePath}\nGUID {guid} ({(guid == NumEditorPaths.SceneGuid ? "unchanged" : "CHANGED")})");
            if (guid != NumEditorPaths.SceneGuid) r.errors.Add("scene GUID changed");

            // source hashes
            sb.Clear();
            foreach (var kv in NumGlbImportMenu.HashSources()) sb.AppendLine($"{kv.Key}  sha256 {kv.Value}");
            r.Section("Source GLB hashes (current)", sb.ToString() + (string.IsNullOrEmpty(NumGlbImportMenu.LastReport) ? "" : "\nImport report:\n" + NumGlbImportMenu.LastReport));

            // hierarchy
            GameObject root = null;
            foreach (var go in scene.GetRootGameObjects()) if (go.name == NumSceneBuilder.RootName) root = go;
            if (root == null) { r.errors.Add("generated root missing - run 2 Build or Rebuild Scene"); return r; }
            string[] required = { "Systems/NUM_AppBootstrap", "Systems/NUM_GameFlow", "Systems/NUM_InputRouter", "Systems/NUM_VariantSelector", "Systems/NUM_MotionRecorder", "Systems/NUM_RideFeedback",
                "Player/XR Origin/Camera Offset", "Player/XR Origin/Left Controller", "Player/XR Origin/Right Controller", "Player/Desktop Preview Rig",
                "Coaster/CartRoot/CartVisual", "Coaster/CartRoot/SeatAnchor", "Coaster/CartRoot/LeftSafetyHandle", "Coaster/CartRoot/RightSafetyHandle", "Coaster/CartRoot/DashboardCanvas", "Coaster/CartRoot/DirectionArrow", "Coaster/MotionController",
                "LevelRoots/Level1_Uphill", "LevelRoots/Level2_Downhill", "LevelRoots/Level3_ComplexRide",
                "Environment/ImportedTrackVisual", "Environment/ProceduralTerrain", "Environment/Mountains", "Environment/Water", "Environment/Trees", "Environment/Bridges", "Environment/Tunnels",
                "WorldUI/TitleBoard", "WorldUI/InstructionsBoard", "WorldUI/SpeedTimeGraphBoard", "WorldUI/CockpitPanels/ObjectiveBoard", "WorldUI/CockpitPanels/PredictionConsole", "WorldUI/CockpitPanels/LevelResultPopup", "WorldUI/CockpitPanels/FinalQuizPanel", "WorldUI/CockpitPanels/CreditsPanel", "Lighting" };
            sb.Clear();
            foreach (var p in required) { bool ok = root.transform.Find(p) != null; sb.AppendLine((ok ? "ok      " : "MISSING ") + p); if (!ok) r.errors.Add("hierarchy missing " + p); }
            var cam = root.transform.Find("Player/XR Origin/Camera Offset");
            bool camInRig = cam != null && cam.GetComponentInChildren<Camera>(true) != null;
            sb.AppendLine((camInRig ? "ok      " : "MISSING ") + "Main Camera inside XR Origin/Camera Offset");
            if (!camInRig) r.errors.Add("Main Camera is not inside the XR rig");
            r.Section("Hierarchy", sb.ToString());

            // singletons
            int cams = 0, listeners = 0, events = 0, origins = 0, boots = 0;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude)) if (c.enabled) cams++;
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include)) listeners++;
            foreach (var e in Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include)) events++;
            foreach (var o in Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>(FindObjectsInactive.Include)) origins++;
            foreach (var b in Object.FindObjectsByType<NumAppBootstrap>(FindObjectsInactive.Include)) boots++;
            r.Section("Singletons", $"active cameras {cams}, audio listeners {listeners}, EventSystems {events} (world buttons use physics raycasts, none needed), XR Origins {origins}, bootstraps {boots}");
            if (cams != 1) r.errors.Add("expected exactly one active camera, found " + cams);
            if (listeners != 1) r.errors.Add("expected exactly one AudioListener, found " + listeners);
            if (events > 1) r.errors.Add("more than one EventSystem");
            if (origins != 1) r.errors.Add("expected one XR Origin, found " + origins);
            if (boots != 1) r.errors.Add("expected one app bootstrap, found " + boots);

            // missing references / scripts
            int missingScripts = 0, missingRefs = 0;
            var refList = new StringBuilder();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                foreach (var comp in t.GetComponents<Component>())
                {
                    if (comp == null) continue;
                    var so = new SerializedObject(comp);
                    var it = so.GetIterator();
                    while (it.NextVisible(true))
                        if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == null && !it.objectReferenceEntityIdValue.Equals(default(EntityId)))
                        { missingRefs++; if (refList.Length < 2000) refList.AppendLine($"{t.name}/{comp.GetType().Name}.{it.propertyPath}"); }
                }
            }
            r.Section("Missing references", $"missing scripts {missingScripts}, broken object references {missingRefs}\n{refList}");
            if (missingScripts > 0) r.errors.Add("missing scripts: " + missingScripts);
            if (missingRefs > 0) r.errors.Add("broken references: " + missingRefs);
            var bootstrap = root.GetComponentInChildren<NumAppBootstrap>(true);
            if (bootstrap != null) foreach (var p in bootstrap.Validate()) r.errors.Add(p);

            // variants
            var config = AssetDatabase.LoadAssetAtPath<NumGameConfig>(NumConfigAssetBuilder.ConfigPath);
            var path = root.GetComponentInChildren<NumTrackPath>(true);
            sb.Clear();
            if (config == null || path == null) r.errors.Add("config or path missing");
            else
            {
                string ce = config.Validate();
                if (ce != null) r.errors.Add("config: " + ce);
                sb.AppendLine("| Variant | Level | Trend | Checkpoint speeds (m/s) | Duration | Valid |");
                sb.AppendLine("|---|---|---|---|---|---|");
                foreach (var l in config.levels)
                    foreach (var v in l.variants)
                    {
                        var lp = LevelPath(root, l.levelNumber) ?? path;
                        var run = new NumRideSimulation(lp, config.physics, v).RunToEnd();
                        var speeds = new List<string>();
                        bool same = true;
                        for (int i = 0; i < v.checkpoints.Count; i++)
                        {
                            var c = run.Checkpoint(v.checkpoints[i].id);
                            float s = c != null ? c.Speed : -1f;
                            speeds.Add($"{v.checkpoints[i].title} {s:0.00}");
                            if (v.measuredCheckpointSpeeds == null || i >= v.measuredCheckpointSpeeds.Length || Mathf.Abs(v.measuredCheckpointSpeeds[i] - s) > 1e-3f) same = false;
                        }
                        var problems = NumVariantRules.Check(lp, config.physics, v, run);
                        sb.AppendLine($"| {v.variantId} | {v.level} | {v.expectedTrend} | {string.Join(", ", speeds)} | {run.finalSample.time:0.0} s | {(problems.Count == 0 && same ? "yes" : "NO")} |");
                        if (!same) r.errors.Add($"{v.variantId}: stored measurements differ from a fresh simulation (determinism)");
                        foreach (var p in problems) r.errors.Add($"{v.variantId}: {p}");
                    }
            }
            r.Section("Variant simulation", sb.ToString());

            // graph-to-motion consistency and analyzer
            sb.Clear();
            if (config != null && path != null)
            {
                var v = config.Level(2).variants[0];
                var run = new NumRideSimulation(LevelPath(root, 2) ?? path, config.physics, v).RunToEnd();
                Vector2 plot = new Vector2(1.6f, 0.9f);
                float tMax = NumGraphMeshBuilder.NiceMax(v.measuredDuration * 1.05f + 0.5f, 5f, 10f), vMax = NumGraphMeshBuilder.NiceMax(v.measuredMaxSpeed + 1f, 5f, 10f);
                float worst = 0f;
                foreach (var s in run.samples)
                {
                    var g = NumGraphMeshBuilder.Map(s.time, s.speed, plot, tMax, vMax);
                    float back = g.y / plot.y * vMax;
                    worst = Mathf.Max(worst, Mathf.Abs(back - s.speed));
                }
                sb.AppendLine($"graph mapping round-trip error over {run.samples.Count} samples: {worst:0.0000} m/s (axis 0-{vMax} m/s, 0-{tMax} s)");
                if (worst > 0.01f) r.errors.Add("graph mapping disagrees with recorded speed");
                float dt = 0f;
                for (int i = 1; i < run.samples.Count; i++) dt = Mathf.Max(dt, Mathf.Abs(run.samples[i].time - run.samples[i - 1].time - config.physics.SampleInterval));
                sb.AppendLine($"10 Hz sampling: worst interval deviation {dt:0.0000} s (last sample may be the stop)");
                float c0 = NumVariantRules.SpeedInSection(run, "curve", true), c1 = NumVariantRules.SpeedInSection(run, "curve", false);
                sb.AppendLine($"curve: speed {c0:0.00} -> {c1:0.00} m/s while heading turns {NumVariantRules.HeadingChange(run, "curve"):0} degrees (velocity changes, speed nearly constant)");
            }
            r.Section("Graph and motion consistency", sb.ToString());

            // state machine + routing
            sb.Clear();
            bool legal = NumGameStateRules.CanTransition(NumGameState.Boot, NumGameState.Introduction) && NumGameStateRules.CanTransition(NumGameState.Ride, NumGameState.CheckpointPause) && NumGameStateRules.CanTransition(NumGameState.FinalQuiz, NumGameState.Transition);
            bool illegal = !NumGameStateRules.CanTransition(NumGameState.Boot, NumGameState.Ride) && !NumGameStateRules.CanTransition(NumGameState.Prediction, NumGameState.LevelComplete) && !NumGameStateRules.CanTransition(NumGameState.Ride, NumGameState.FinalQuiz);
            sb.AppendLine($"legal transitions accepted: {legal}; illegal transitions rejected: {illegal}");
            for (int s = 0; s <= 3; s++) sb.AppendLine($"final score {s} -> {NumSceneRouter.Route(s)}");
            bool routing = NumSceneRouter.Route(3) == NumRouteDestination.NextTopic && NumSceneRouter.Route(2) == NumRouteDestination.RestartLevel2 && NumSceneRouter.Route(1) == NumRouteDestination.RestartLevel1 && NumSceneRouter.Route(0) == NumRouteDestination.RestartLevel1;
            if (!legal || !illegal || !routing) r.errors.Add("state machine or routing incorrect");
            string next = config != null ? config.nextTopicSceneName : "";
            sb.AppendLine(string.IsNullOrEmpty(next) ? "next topic scene: not configured -> safe completion panel + LessonCompleted event (set NUM_GameConfig.nextTopicSceneName to enable)" : "next topic scene: " + next);
            r.Section("State machine and routing", sb.ToString());

            // input bindings
            var router = root.GetComponentInChildren<NumInputRouter>(true);
            int tpd = root.GetComponentsInChildren<UnityEngine.InputSystem.XR.TrackedPoseDriver>(true).Length;
            bool inputs = router != null && router.xr is NumXRInteractionBinder && router.desktop is NumDesktopInteractionDriver && tpd == 3;
            r.Section("XR and desktop bindings", $"router {(router != null)}, XR binder {(router != null && router.xr != null)}, desktop driver {(router != null && router.desktop != null)}, tracked pose drivers {tpd}");
            if (!inputs) r.errors.Add("XR/desktop input bindings incomplete");

            // dependencies
            sb.Clear();
            var bad = new List<string>();
            int count = 0;
            foreach (var d in AssetDatabase.GetDependencies(NumEditorPaths.ScenePath, true))
            {
                count++;
                bool ok = false;
                foreach (var pre in AllowedDependencyPrefixes) if (d.StartsWith(pre)) ok = true;
                if (!ok) bad.Add(d);
            }
            sb.AppendLine($"{count} dependencies; outside the allowed set: {bad.Count}");
            foreach (var b in bad) sb.AppendLine("  " + b);
            if (bad.Count > 0) r.errors.Add("scene depends on assets outside the lesson: " + string.Join(", ", bad));
            r.Section("Dependency audit", sb.ToString());

            // generated files
            sb.Clear();
            int gen = 0;
            foreach (var g in AssetDatabase.FindAssets("", new[] { NumEditorPaths.Generated })) { var p = AssetDatabase.GUIDToAssetPath(g); if (!AssetDatabase.IsValidFolder(p)) { gen++; if (gen <= 40) sb.AppendLine(p); } }
            sb.AppendLine($"total generated assets: {gen}");
            foreach (var pp in new[] { NumEditorPaths.HillPrefab, NumEditorPaths.HelixPrefab, NumEditorPaths.LoopPrefab })
            {
                var pr = AssetDatabase.LoadAssetAtPath<GameObject>(pp);
                sb.AppendLine($"{Path.GetFileName(pp)}: {(pr != null ? pr.transform.childCount.ToString() : "MISSING")} top-level nodes");
            }
            r.Section("Generated files and course extraction", sb.ToString());

            // attribution
            string attr = NumEditorPaths.Documentation + "/ThirdPartyAttribution.md";
            bool attrOk = File.Exists(attr) && File.ReadAllText(attr).Contains("Roller coaster cart") && File.ReadAllText(attr).Contains("Roller Coaster pack");
            var credits = root.GetComponentInChildren<NumCreditsPresenter>(true);
            bool creditsOk = credits != null && credits.attribution.Contains("SuperSnazzyBear") && credits.attribution.Contains("Cihan");
            r.Section("Attribution", $"ThirdPartyAttribution.md {(attrOk ? "ok" : "MISSING")}, in-game credits {(creditsOk ? "ok" : "MISSING")}");
            if (!attrOk || !creditsOk) r.errors.Add("attribution incomplete");

            // tests
            sb.Clear();
            foreach (var f in new[] { "editmode.xml", "playmode.xml" })
            {
                string p = NumEditorPaths.ReportFolder + "/" + f;
                if (!File.Exists(p)) { sb.AppendLine(f + ": not run yet"); continue; }
                string x = File.ReadAllText(p);
                sb.AppendLine(f + ": " + Attr(x, "result") + " total " + Attr(x, "total") + ", passed " + Attr(x, "passed") + ", failed " + Attr(x, "failed"));
            }
            r.Section("Automated tests", sb.ToString());
            r.Section("Remaining headset-only checks", "- Text legibility of the cockpit panels and world cards at the target headset resolution.\n- Seated eye height and recenter on the target device.\n- Comfort of the drop and banking with vignette Off/Low/Medium/High.\n- Controller ray reach to every button; grip on the safety handles.\n- Haptic pulse strength at checkpoints.\n- Frame pacing at 72 FPS on the target headset.");
            return r;
        }

        static NumTrackPath LevelPath(GameObject root, int level)
        {
            foreach (var lc in root.GetComponentsInChildren<NumLevelController>(true)) if (lc.definition != null && lc.definition.levelNumber == level) return lc.path;
            return null;
        }

        static string Attr(string xml, string name)
        {
            int i = xml.IndexOf(" " + name + "=\"");
            if (i < 0) return "?";
            i += name.Length + 3;
            int j = xml.IndexOf('"', i);
            return j > i ? xml.Substring(i, j - i) : "?";
        }
    }
}