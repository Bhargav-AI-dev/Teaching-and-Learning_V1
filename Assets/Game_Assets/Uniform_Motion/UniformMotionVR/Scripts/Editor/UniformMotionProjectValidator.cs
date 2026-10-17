using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>Checks the saved scene: exact path, single root, hierarchy, wiring, data, cameras/listeners/event
    /// systems, missing scripts, uniform-motion physics rules, active level roots, UI and dependencies.</summary>
    public static class UniformMotionProjectValidator
    {
        public static string Summary { get; private set; } = "";

        static readonly string[] RequiredPaths =
        {
            "Systems/UniformMotionBootstrap", "Systems/UniformMotionSceneBindings", "Systems/UniformSimulationClock", "Systems/UniformMotionGameFlow",
            "Systems/UniformMotionLevelDirector", "Systems/UniformVariantDeck", "Systems/UniformInputRouter", "Systems/UniformReplaySystem", "Systems/UniformAssessment",
            "Systems/XRInteractionManager", "Systems/EventSystem",
            "Player/XROrigin/CameraOffset/Main Camera", "Player/XROrigin/LeftController", "Player/XROrigin/RightController", "Player/DesktopFallback",
            "Arena/PlayDeck", "Arena/Terrain", "Arena/CanyonBackdrop", "Arena/Water", "Arena/Mountains", "Arena/TreesBushesPlants", "Arena/RocksLogsGrass", "Arena/WoodenPlatforms", "Arena/Lighting",
            "MeasurementLane/StraightRail", "MeasurementLane/MetreRuler", "MeasurementLane/TimeBreadcrumbs", "MeasurementLane/TargetRoot", "MeasurementLane/LearnerPredictionMarker",
            "MeasurementLane/CorrectPositionReveal", "MeasurementLane/GuidedLauncher", "MeasurementLane/BallPool", "MeasurementLane/MissBoundary",
            "LevelRoots/Level01_StationaryTargets", "LevelRoots/Level02_ConstantVelocity", "LevelRoots/Level03_FutureInterception",
            "WorldUI/HeaderBoard", "WorldUI/HowToPlayBoard", "WorldUI/PhysicsBoard", "WorldUI/ObjectiveBoard", "WorldUI/TelemetryBoard", "WorldUI/EvidencePanel",
            "WorldUI/EvidencePanel/PositionTimeGraph", "WorldUI/FailurePopup", "WorldUI/LevelCompletePopup", "WorldUI/QuizPanel", "WorldUI/TopicCompletePanel", "WorldUI/PausePanel"
        };

        public static bool Validate(List<string> errors, List<string> warnings, StringBuilder info)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != UniformMotionSourceAssetCatalog.ScenePath) scene = EditorSceneManager.OpenScene(UniformMotionSourceAssetCatalog.ScenePath, OpenSceneMode.Single);
            GameObject root = null;
            int roots = 0;
            foreach (var go in scene.GetRootGameObjects()) if (go.name == UniformMotionSceneBuilder.RootName) { root = go; roots++; }
            if (roots != 1) { errors.Add("expected exactly one " + UniformMotionSceneBuilder.RootName + ", found " + roots); return false; }
            info.AppendLine("scene: " + scene.path + " (root objects: " + scene.GetRootGameObjects().Length + ")");
            foreach (var path in RequiredPaths) if (root.transform.Find(path) == null) errors.Add("missing hierarchy node " + UniformMotionSceneBuilder.RootName + "/" + path);

            int missingScripts = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            if (missingScripts > 0) errors.Add(missingScripts + " missing script(s) in the scene");

            var cams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include);
            int enabledCams = 0;
            foreach (var c in cams) if (c.enabled && c.gameObject.activeInHierarchy) enabledCams++;
            if (enabledCams != 1) errors.Add("expected exactly one active camera, found " + enabledCams);
            if (Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include).Length != 1) errors.Add("expected exactly one AudioListener");
            if (Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include).Length != 1) errors.Add("expected exactly one EventSystem");

            var b = root.GetComponentInChildren<UniformMotionSceneBindings>(true);
            UniformMotionBootstrap.Validate(b, errors);
            if (b != null)
            {
                int active = 0;
                foreach (var lr in b.levelRoots) if (lr != null && lr.activeSelf) active++;
                if (active != 1) errors.Add("exactly one level root must be active in the saved scene (found " + active + ")");
                CheckBallsAndTargets(b, errors);
                if (b.quiz != null && (b.quiz.questions == null || b.quiz.questions.Length != 3)) errors.Add("the final assessment must have exactly three questions");
                if (b.launcher != null && Mathf.Abs(b.launcher.Muzzle.y - b.settings.laneHeight) > 1e-3f) errors.Add("launcher muzzle is not at lane height");
                info.AppendLine("variants: L1 " + b.levelDefinitions[0].variants.Count + ", L2 " + b.levelDefinitions[1].variants.Count + ", L3 " + b.levelDefinitions[2].variants.Count);
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponent<UnityEngine.AI.NavMeshAgent>() != null) errors.Add("NavMeshAgent found on " + t.name);
                if (t.GetComponent<WheelCollider>() != null) errors.Add("WheelCollider found on " + t.name);
            }
            bool inBuild = false;
            foreach (var s in EditorBuildSettings.scenes) if (s.path == UniformMotionSourceAssetCatalog.ScenePath) inBuild = true;
            if (!inBuild) warnings.Add("Unfirom_Motion.unity is not in Build Settings (add it manually: File > Build Profiles > Scene List)");

            var audit = UniformMotionDependencyAudit.Run();
            info.Append(UniformMotionDependencyAudit.Describe(audit));
            foreach (var o in audit.outside) errors.Add("dependency outside the allowed folders: " + o);

            Summary = errors.Count + " error(s), " + warnings.Count + " warning(s)";
            return errors.Count == 0;
        }

        static void CheckBallsAndTargets(UniformMotionSceneBindings b, List<string> errors)
        {
            if (b.ballPool == null) return;
            for (int i = 0; i < b.ballPool.balls.Length; i++)
            {
                var ball = b.ballPool.balls[i];
                if (ball == null) { errors.Add("ball " + (i + 1) + " missing"); continue; }
                var rb = ball.GetComponent<Rigidbody>();
                if (rb != null && (!rb.isKinematic || rb.useGravity)) errors.Add(ball.name + " must be kinematic without gravity (assessed motion is analytic)");
                if (ball.GetComponentInChildren<Animator>(true) != null) errors.Add(ball.name + " must not use animation for translation");
            }
            if (b.targetPool == null) return;
            foreach (var t in b.targetPool.standTargets)
                if (t == null || t.GetComponentInChildren<UniformTargetHitSensor>(true) == null) errors.Add("stand target without hit sensor");
            if (b.targetPool.railTarget == null || b.targetPool.railTarget.GetComponentInChildren<UniformTargetHitSensor>(true) == null) errors.Add("rail target without hit sensor");
            foreach (var rb in b.targetPool.GetComponentsInChildren<Rigidbody>(true)) if (!rb.isKinematic || rb.useGravity) errors.Add("target rigidbody must be kinematic: " + rb.name);
        }
    }
}