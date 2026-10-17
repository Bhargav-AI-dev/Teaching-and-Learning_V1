using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>
    /// Reports missing bindings/scripts, duplicate train IDs, bad rails/variants, missing colliders, external art
    /// dependencies, camera/AudioListener mistakes, locomotion components, forbidden runtime searches and Build Settings.
    /// </summary>
    public static class VelocitySceneValidator
    {
        public sealed class Report
        {
            public readonly List<string> errors = new List<string>();
            public readonly List<string> warnings = new List<string>();
            public readonly List<string> info = new List<string>();
        }

        static readonly string[] AllowedRoots =
        {
            "Assets/Game_Assets/Velocity/", "Packages/", "Assets/TextMesh Pro/Shaders/", "Assets/TextMesh Pro/Resources/", "Assets/TextMesh Pro/Fonts/",
            "Assets/Scenes/Velocity.unity", "Assets/Settings/"
        };

        [MenuItem("Tools/Velocity VR/Validate Scene")]
        public static void ValidateFromMenu()
        {
            var r = Validate(true);
            EditorUtility.DisplayDialog("Velocity validation", r.errors.Count + " errors, " + r.warnings.Count + " warnings.\nSee Logs/VelocityVR/validation.txt", "OK");
        }

        public static void BatchValidate()
        {
            var r = Validate(true);
            EditorApplication.Exit(r.errors.Count == 0 ? 0 : 2);
        }

        public static Report Validate(bool write)
        {
            var r = new Report();
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != VelocityLayout.ScenePath) scene = EditorSceneManager.OpenScene(VelocityLayout.ScenePath, OpenSceneMode.Single);
            r.info.Add("Scene: " + scene.path);

            var all = new List<GameObject>();
            foreach (var root in scene.GetRootGameObjects()) all.AddRange(root.GetComponentsInChildren<Transform>(true).Select(t => t.gameObject));
            int missing = all.Sum(g => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g));
            if (missing > 0) r.errors.Add(missing + " missing script reference(s) in the scene");
            else r.info.Add("No missing scripts (" + all.Count + " objects)");

            var velocityRoot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Velocity_Root");
            if (velocityRoot == null) { r.errors.Add("Velocity_Root is missing"); return Finish(r, write); }
            foreach (var path in new[] { "Systems/VelocityBootstrap", "Systems/VelocitySceneBindings", "Systems/VelocityGameFlow", "Systems/VelocityLevelManager", "Systems/VelocityAdaptiveVariantManager",
                "Systems/VelocityInputRouter", "Systems/VelocityReplaySystem", "Systems/VelocityQuizSystem", "Player/XROrigin/CameraOffset/Main Camera", "Player/XROrigin/LeftController",
                "Player/XROrigin/RightController", "Player/DesktopFallbackRig", "SharedEnvironment/StationWrapper", "SharedEnvironment/Mountains", "SharedEnvironment/Trees", "SharedEnvironment/Water",
                "SharedEnvironment/Lamps", "SharedEnvironment/OperatorPlatform", "SharedEnvironment/Lighting", "LevelRoots/Level01_CatchUp", "LevelRoots/Level02_DirectionDelivery",
                "LevelRoots/Level03_HeadOnRescue", "Trains/TrainA_Blue", "Trains/TrainB_Red", "Interactions/StartSignalLever", "Interactions/DirectionLeverA", "Interactions/DirectionLeverB",
                "Interactions/CrossingSignalLever", "Interactions/StationGateA", "Interactions/StationGateB", "Interactions/EmergencyBrakeLever", "Cameras/OverviewCamera",
                "Cameras/SelectedTrainFollowCamera", "Cameras/CameraMonitor", "UI/TitleBoard", "UI/ThreeLevelsBoard", "UI/VelocityConsole", "UI/ActiveObjectivePanel",
                "UI/TrainWorldLabels", "UI/FailurePopup", "UI/LevelCompletePopup", "UI/FinalQuizPanel", "UI/PausePanel" })
                if (velocityRoot.transform.Find(path) == null) r.errors.Add("Hierarchy: Velocity_Root/" + path + " missing");

            var bindings = velocityRoot.GetComponentInChildren<VelocitySceneBindings>(true);
            if (bindings == null) r.errors.Add("VelocitySceneBindings missing");
            else
            {
                var errs = new List<string>();
                bindings.Validate(errs);
                r.errors.AddRange(errs.Select(e => "Binding: " + e));
                if (errs.Count == 0) r.info.Add("All VelocitySceneBindings references assigned");
            }

            var trains = velocityRoot.GetComponentsInChildren<VelocityTrainController>(true);
            int a = trains.Count(t => t.Id == VelocityTrainId.A), b = trains.Count(t => t.Id == VelocityTrainId.B);
            if (a != 1 || b != 1) r.errors.Add("Expected exactly one Train A and one Train B, found A=" + a + " B=" + b);
            foreach (var t in trains)
            {
                var col = t.GetComponent<Collider>();
                if (col == null || !col.isTrigger) r.errors.Add(t.name + ": needs a trigger collider");
                var rb = t.GetComponent<Rigidbody>();
                if (rb == null || !rb.isKinematic) r.errors.Add(t.name + ": needs a kinematic Rigidbody");
                if (t.GetComponentInChildren<Camera>(true) != null) r.errors.Add(t.name + ": a camera rides on a train");
            }

            foreach (var target in velocityRoot.GetComponentsInChildren<VelocityPointerTarget>(true))
                if (target.GetComponentInChildren<Collider>(true) == null) r.errors.Add(Path(target.transform) + ": pointer target without collider");

            foreach (var level in velocityRoot.GetComponentsInChildren<VelocityLevelRoot>(true))
            {
                var def = level.Definition;
                if (def == null) { r.errors.Add(level.name + ": no definition"); continue; }
                if (def.VariantCount < 3) r.errors.Add(level.name + ": fewer than 3 variants");
                for (int i = 0; i < level.RailCount; i++)
                {
                    var rail = level.Rail(i);
                    if (rail.MaximumDistance <= rail.MinimumDistance) r.errors.Add(Path(rail.transform) + ": bad rail bounds");
                    if (Mathf.Abs(rail.PositiveDirection.magnitude - 1f) > 1e-3f) r.errors.Add(Path(rail.transform) + ": direction not normalised");
                }
                float half = VelocityLayout.TrainLengthMetres * 0.5f + 0.6f;
                foreach (var v in def.variants)
                {
                    var ra = level.Rail(v.railIndexA); var rb2 = level.Rail(v.railIndexB);
                    if (v.startDistanceA - half < ra.MinimumDistance || v.startDistanceA + half > ra.MaximumDistance) r.errors.Add(v.name + ": Train A start outside its rail");
                    if (v.startDistanceB - half < rb2.MinimumDistance || v.startDistanceB + half > rb2.MaximumDistance) r.errors.Add(v.name + ": Train B start outside its rail");
                    if (def.objectiveType == VelocityObjectiveType.DirectionDelivery)
                    {
                        if (Mathf.Abs(v.crossingDistanceA - VelocityLayout.L2CrossingDistanceA) > 0.01f || Mathf.Abs(v.crossingDistanceB - VelocityLayout.L2CrossingDistanceB) > 0.01f)
                            r.errors.Add(v.name + ": crossing distances do not match the rail geometry");
                    }
                    if (def.objectiveType == VelocityObjectiveType.HeadOnRescue && v.startDistanceA + half >= v.dangerCentre - v.dangerHalfWidth)
                        r.errors.Add(v.name + ": Train A starts inside the danger zone");
                }
                r.info.Add(level.name + ": " + def.VariantCount + " variants, " + level.RailCount + " rail(s)");
            }

            var quiz = velocityRoot.GetComponentInChildren<VelocityQuizController>(true);
            if (quiz == null || quiz.QuestionCount != 3) r.errors.Add("Final quiz must have exactly three questions");
            else
            {
                int[] expected = { 1, 1, 2 };
                for (int i = 0; i < 3; i++) if (quiz.Question(i) == null || quiz.Question(i).correctIndex != expected[i]) r.errors.Add("Quiz question " + (i + 1) + " correct answer wrong");
            }

            var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include);
            if (listeners.Length != 1) r.errors.Add("Expected exactly one AudioListener, found " + listeners.Length);
            var cams = velocityRoot.GetComponentsInChildren<Camera>(true);
            var head = bindings != null ? bindings.headCamera : null;
            foreach (var c in cams)
            {
                if (c == head) continue;
                if (c.targetTexture == null) r.errors.Add(Path(c.transform) + ": secondary camera must render to the monitor RenderTexture");
                if (c.stereoTargetEye != StereoTargetEyeMask.None) r.errors.Add(Path(c.transform) + ": secondary camera must not target the headset");
                if (c.CompareTag("MainCamera")) r.errors.Add(Path(c.transform) + ": secondary camera tagged MainCamera");
            }
            if (head != null && head.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>() == null) r.errors.Add("Head camera has no TrackedPoseDriver");
            foreach (var mb in velocityRoot.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                string n = mb.GetType().Name;
                if (n.Contains("Locomotion") || n.Contains("Teleport") || n.Contains("SnapTurn") || n.Contains("ContinuousMove")) r.errors.Add(Path(mb.transform) + ": locomotion component " + n);
            }

            var deps = AssetDatabase.GetDependencies(scene.path, true);
            var external = deps.Where(d => !AllowedRoots.Any(root => d.StartsWith(root, StringComparison.Ordinal))).ToList();
            foreach (var d in external) r.errors.Add("External dependency: " + d);
            var supplied = deps.Where(d => d.StartsWith(VelocityLayout.SourceRoot + "/", StringComparison.Ordinal) && !d.Contains("/TrainVelocityVR/")).ToList();
            r.info.Add("Scene dependencies: " + deps.Length + " (external: " + external.Count + "); supplied source assets used directly: " + string.Join(", ", supplied));
            var generated = deps.Where(d => d.Contains("/TrainVelocityVR/Generated/Prefabs/")).ToList();
            r.info.Add("Generated prefabs used: " + string.Join(", ", generated.Select(System.IO.Path.GetFileName)));

            string runtimeDir = VelocityAssetFactory.Root + "/Scripts/Runtime";
            foreach (var file in Directory.GetFiles(runtimeDir, "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                foreach (var bad in new[] { "FindObjectOfType", "FindObjectsOfType", "FindAnyObjectByType", "FindFirstObjectByType", "GameObject.Find(", "FindWithTag", "FindGameObjectsWithTag", "System.Reflection" })
                    if (text.Contains(bad)) r.errors.Add(System.IO.Path.GetFileName(file) + ": uses " + bad);
            }

            bool inBuild = EditorBuildSettings.scenes.Any(s => s.path == VelocityLayout.ScenePath && s.enabled);
            if (!inBuild) r.errors.Add("Velocity.unity is not enabled in Build Settings");
            else r.info.Add("Velocity.unity is in Build Settings");
            return Finish(r, write);
        }

        static Report Finish(Report r, bool write)
        {
            if (!write) return r;
            var sb = new StringBuilder();
            sb.AppendLine("Velocity scene validation " + DateTime.Now.ToString("s"));
            sb.AppendLine("ERRORS: " + r.errors.Count);
            foreach (var e in r.errors) sb.AppendLine("  [E] " + e);
            sb.AppendLine("WARNINGS: " + r.warnings.Count);
            foreach (var w in r.warnings) sb.AppendLine("  [W] " + w);
            sb.AppendLine("INFO:");
            foreach (var i in r.info) sb.AppendLine("  " + i);
            Directory.CreateDirectory("Logs/VelocityVR");
            File.WriteAllText("Logs/VelocityVR/validation.txt", sb.ToString());
            Debug.Log("[Velocity] Validation: " + r.errors.Count + " errors, " + r.warnings.Count + " warnings");
            return r;
        }

        static string Path(Transform t)
        {
            string p = t.name;
            while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }
    }
}