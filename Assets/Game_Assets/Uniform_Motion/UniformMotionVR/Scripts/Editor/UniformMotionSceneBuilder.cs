using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using L = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionLayout;
using MF = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionMaterialFactory;
using MK = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionMeshKit;
using PF = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionPrefabFactory;
using UI = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionUIKit;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>
    /// Idempotently prepares the generated assets and (re)builds only UniformMotionVR_Root inside the exact scene
    /// Assets/Scenes/Unfirom_Motion.unity, re-using the scene's Main Camera and Directional Light, wires every reference
    /// explicitly and saves the scene. Running it twice gives the same single root.
    /// </summary>
    public static class UniformMotionSceneBuilder
    {
        public const string RootName = "UniformMotionVR_Root";
        public static string LastReport { get; private set; } = "";

        [MenuItem("Tools/Uniform Motion VR/Build Scene (Unfirom_Motion)", false, 1)]
        static void MenuBuild()
        {
            if (Build(out string report)) EditorUtility.DisplayDialog("Uniform Motion VR", "Scene built and validated.\n\n" + UniformMotionProjectValidator.Summary, "OK");
            else EditorUtility.DisplayDialog("Uniform Motion VR", "Build stopped:\n" + report, "OK");
        }

        public static bool Build(out string report)
        {
            var log = new StringBuilder();
            report = "";
            if (!File.Exists(UniformMotionSourceAssetCatalog.ScenePath)) { report = "Scene not found: " + UniformMotionSourceAssetCatalog.ScenePath; Debug.LogError(report); return false; }
            // Open the scene first: opening a scene unloads assets created before it.
            var scene = EditorSceneManager.OpenScene(UniformMotionSourceAssetCatalog.ScenePath, OpenSceneMode.Single);
            MF.ResetCaches();
            MK.ResetCache();
            PF.ResetCaches();

            var missing = UniformMotionSourceAssetCatalog.Validate();
            if (missing.Count > 0) { report = "Missing supplied assets:\n" + string.Join("\n", missing); Debug.LogError(report); return false; }
            foreach (var f in new[] { "Generated/Imported/Ball", "Generated/Imported/ArcheryTarget", "Generated/Materials", "Generated/Meshes", "Generated/Prefabs", "Generated/ImportReports",
                                      "Data/Levels", "Data/Variants", "Data/Quiz", "Data/Settings", "Prefabs/Gameplay", "Prefabs/Environment", "Prefabs/UI", "Prefabs/XR" })
                MF.EnsureFolder(UniformMotionSourceAssetCatalog.FeatureRoot + "/" + f);

            // ---------------- assets
            var ballMesh = UniformMotionGlbBallImporter.Import(L.BallRadius, out string ballReport);
            log.AppendLine(ballReport);
            if (!UniformMotionTargetArchiveGuide.EnsureExtracted(out string targetReport)) { report = targetReport; return false; }
            log.AppendLine(targetReport);
            var palette = MF.Materials();
            MF.Font();
            var data = UniformMotionDataFactory.Build();
            if (data.errors.Count > 0) { report = "Variant validation failed:\n" + string.Join("\n", data.errors); Debug.LogError(report); return false; }
            PF.SetBallMesh(ballMesh);
            var ballPrefabs = new[] { PF.BallPrefab(UniformMotionLevelId.Level1StationaryTargets), PF.BallPrefab(UniformMotionLevelId.Level2ConstantVelocity), PF.BallPrefab(UniformMotionLevelId.Level3FutureInterception) };
            var standPrefab = PF.TargetPrefab(PF.TargetKind.Stand, "UM_StandTarget");
            var railPrefab = PF.TargetPrefab(PF.TargetKind.Rail, "UM_RailTarget");
            var facePrefab = PF.TargetPrefab(PF.TargetKind.Face, "UM_TargetFace");
            var footprintPrefab = PF.TargetPrefab(PF.TargetKind.Footprint, "UM_Footprint");
            var handL = PF.HandProxyPrefab(true);
            var handR = PF.HandProxyPrefab(false);
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(UniformMotionSourceAssetCatalog.FeatureRoot + "/Input/UniformMotionVR.inputactions");

            // ---------------- scene: keep camera + light, replace only our root
            GameObject cameraGo = null, lightGo = null, oldRoot = null;
            foreach (var go in scene.GetRootGameObjects()) if (go.name == RootName) oldRoot = go;
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) if (cam.gameObject.name == "Main Camera" && cam.gameObject.scene == scene) cameraGo = cam.gameObject;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) if (light.type == LightType.Directional && light.gameObject.scene == scene) lightGo = light.gameObject;
            if (cameraGo != null)
            {
                cameraGo.transform.SetParent(null, true);
                // children added by a previous build (desktop hands) are rebuilt below
                for (int i = cameraGo.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(cameraGo.transform.GetChild(i).gameObject);
                foreach (var tpd in cameraGo.GetComponents<UnityEngine.InputSystem.XR.TrackedPoseDriver>()) Object.DestroyImmediate(tpd);
            }
            if (lightGo != null) lightGo.transform.SetParent(null, true);
            if (oldRoot != null) Object.DestroyImmediate(oldRoot);
            if (lightGo == null) { lightGo = new GameObject("Directional Light"); lightGo.AddComponent<Light>().type = LightType.Directional; }

            var root = new GameObject(RootName);
            var systems = UI.Node("Systems", root.transform, Vector3.zero).transform;
            var player = UI.Node("Player", root.transform, Vector3.zero).transform;
            var arena = UI.Node("Arena", root.transform, Vector3.zero).transform;
            var lane = UI.Node("MeasurementLane", root.transform, Vector3.zero).transform;
            var levelRootsT = UI.Node("LevelRoots", root.transform, Vector3.zero).transform;
            var worldUI = UI.Node("WorldUI", root.transform, Vector3.zero).transform;

            // systems
            var bootstrap = Sys<UniformMotionBootstrap>(systems, "UniformMotionBootstrap");
            var bindings = Sys<UniformMotionSceneBindings>(systems, "UniformMotionSceneBindings");
            var clock = Sys<UniformSimulationClock>(systems, "UniformSimulationClock");
            var flow = Sys<UniformMotionGameFlowController>(systems, "UniformMotionGameFlow");
            var director = Sys<UniformMotionLevelDirector>(systems, "UniformMotionLevelDirector");
            var deck = Sys<UniformMotionVariantDeck>(systems, "UniformVariantDeck");
            var router = Sys<UniformMotionInputRouter>(systems, "UniformInputRouter");
            var haptics = router.gameObject.AddComponent<UniformMotionHapticFeedback>();
            var modeSelector = router.gameObject.AddComponent<UniformMotionXRModeSelector>();
            var recorder = Sys<UniformReplayRecorder>(systems, "UniformReplaySystem");
            var replay = recorder.gameObject.AddComponent<UniformReplayController>();
            var nextTopic = Sys<UniformMotionNextTopicRouter>(systems, "UniformAssessment");
            var coordinator = Sys<UniformTrialCoordinator>(systems, "UniformTrialCoordinator");
            var detector = coordinator.gameObject.AddComponent<UniformSweptHitDetector>();
            var handler = coordinator.gameObject.AddComponent<UniformBallHandler>();
            var audioHooks = Sys<UniformMotionAudioHooks>(systems, "UniformAudio");
            var src = audioHooks.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            audioHooks.source = src;
            var xrim = UI.Node("XRInteractionManager", systems, Vector3.zero);
            var xrimType = System.Type.GetType("UnityEngine.XR.Interaction.Toolkit.XRInteractionManager, Unity.XR.Interaction.Toolkit");
            if (xrimType != null) xrim.AddComponent(xrimType);
            var es = UI.Node("EventSystem", systems, Vector3.zero);
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            // player
            var rig = UniformMotionRigBuilder.Build(player, cameraGo, actions, handL, handR);

            // arena + lighting
            UniformMotionEnvironmentBuilder.BuildArena(arena, out Transform[] propLayouts);
            var lighting = UI.Node("Lighting", arena, Vector3.zero).transform;
            lightGo.transform.SetParent(lighting, false);
            lightGo.name = "Directional Light";
            lightGo.transform.SetPositionAndRotation(new Vector3(0f, 20f, 0f), Quaternion.Euler(40f, -32f, 0f));
            var sun = lightGo.GetComponent<Light>();
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            ApplyRenderSettings(sun);

            // measurement lane
            var laneRail = lane.gameObject.AddComponent<UniformLaneRail>();
            var railParts = UniformMotionEnvironmentBuilder.BuildRail(lane);
            var launcher = BuildLauncher(lane, palette, out UniformLauncherSocket socket, out UniformPressRelay launcherRelay);
            var pool = BuildBallPool(lane, ballPrefabs, palette, out Transform ghostBall);
            var targets = UI.Node("TargetRoot", lane, Vector3.zero).transform;
            var targetPool = targets.gameObject.AddComponent<UniformTargetPool>();
            for (int i = 0; i < 3; i++)
            {
                var t = PF.Instantiate(standPrefab, targets, "StandTarget_" + (i + 1));
                t.transform.position = L.Muzzle + Quaternion.Euler(0f, -21f + 21f * i, 0f) * Vector3.forward * (7f + i);
                var mover = t.GetComponent<UniformTargetMover>();
                mover.slotIndex = i;
                targetPool.standTargets[i] = mover;
            }
            var railTarget = PF.Instantiate(railPrefab, targets, "RailTarget");
            railTarget.transform.position = new Vector3(-2f, L.LaneHeight, L.RailDepth);
            targetPool.railTarget = railTarget.GetComponent<UniformTargetMover>();
            targetPool.railTarget.View.SetState(UniformTargetVisualState.Hidden);
            var ghost = PF.Instantiate(facePrefab, targets, "ReplayGhostTarget");
            targetPool.ghostTarget = ghost.GetComponent<UniformTargetView>();
            targetPool.ghostTarget.SetState(UniformTargetVisualState.Hidden);
            var learner = Marker(lane, facePrefab, "LearnerPredictionMarker", UniformTargetVisualState.Prediction, "YOUR MARKER", UI.Yellow);
            var reveal = Marker(lane, facePrefab, "CorrectPositionReveal", UniformTargetVisualState.Reveal, "CORRECT POSITION", MF.Hex(0x45E07A));
            var crumbs = BuildBreadcrumbs(lane, footprintPrefab, palette);
            var miss = UI.Node("MissBoundary", lane, new Vector3(0f, L.LaneHeight, 22f));

            laneRail.laneRoot = railParts.straightRail;
            laneRail.depthFollowers = new[] { railParts.metreRuler };
            laneRail.leftEnd = railParts.leftEnd;
            laneRail.launcherMuzzle = launcher.socketPoint;
            laneRail.length = L.RailLength;
            laneRail.baseDepth = L.RailDepth;
            laneRail.rulerLabels = railParts.labels;
            laneRail.directionCaption = railParts.caption;
            var ruler = railParts.rulerCollider.gameObject.AddComponent<UniformRulerInteractor>();
            ruler.pointerColliders = new Collider[] { railParts.rulerCollider };
            ruler.rail = laneRail;
            ruler.step = data.settings.markerStep;

            // level roots + controllers
            var l1 = Level<UniformMotionLevel01Controller>(levelRootsT, "Level01_StationaryTargets", data.levels[0], propLayouts);
            var l2 = Level<UniformMotionLevel02Controller>(levelRootsT, "Level02_ConstantVelocity", data.levels[1], propLayouts);
            var l3 = Level<UniformMotionLevel03Controller>(levelRootsT, "Level03_FutureInterception", data.levels[2], propLayouts);
            l2.gameObject.SetActive(false);
            l3.gameObject.SetActive(false);
            director.levels = new UniformMotionLevelControllerBase[] { l1, l2, l3 };
            director.railObjects = new[] { railParts.straightRail.gameObject, railParts.metreRuler.gameObject };
            railParts.straightRail.gameObject.SetActive(false);
            railParts.metreRuler.gameObject.SetActive(false);

            // world UI
            var ui = UniformMotionUIBuilder.Build(worldUI, data.quiz);
            ui.hud.SetLevel(data.levels[0]);
            ui.hud.SetCounter(true, "TARGETS: 0/3");
            ui.hud.SetInstruction("Press START (ENTER / A).");

            // ---------------- explicit wiring
            bootstrap.bindings = bindings;
            flow.bindings = bindings;
            clock.stepSeconds = data.settings.clockStepSeconds;
            clock.maxFrameSeconds = data.settings.maxFrameSeconds;
            coordinator.clock = clock;
            coordinator.detector = detector;
            coordinator.recorder = recorder;
            detector.mask = ~(1 << UI.UILayer);
            replay.recorder = recorder;
            replay.ghostBall = ghostBall;
            replay.ghostTarget = targetPool.ghostTarget;
            handler.pool = pool;
            handler.socket = socket;
            handler.desktopHoldAnchor = rig.desktopHold;
            handler.ballRelays = new UniformPressRelay[3];
            for (int i = 0; i < 3; i++) handler.ballRelays[i] = pool.balls[i].GetComponent<UniformPressRelay>();
            handler.launcherRelay = launcherRelay;
            router.xrSourceBehaviour = rig.xrInput;
            router.desktopSourceBehaviour = rig.desktop;
            router.flow = flow;
            router.ballHandler = handler;
            router.modeSelector = modeSelector;
            router.locomotion = rig.locomotion;
            rig.locomotion.areas = UniformMotionEnvironmentBuilder.WalkAreas.ToArray();
            foreach (var surface in UniformMotionEnvironmentBuilder.WalkSurfaces)
            {
                var tp = surface.gameObject.AddComponent<UniformTeleportSurface>();
                tp.pointerColliders = new Collider[] { surface };
                tp.locomotion = rig.locomotion;
            }
            router.pointerMask = ~(1 << PF.IgnoreRaycastLayer);
            haptics.router = router;
            haptics.amplitude = data.settings.hapticAmplitude;
            modeSelector.xrOnly = rig.xrOnly;
            modeSelector.desktopOnly = new[] { rig.desktopHands.gameObject };
            modeSelector.xrTrackingBehaviours = rig.tracking;
            nextTopic.nextTopicSceneName = data.settings.nextTopicSceneName;

            bindings.settings = data.settings;
            bindings.levelDefinitions = data.levels;
            bindings.clock = clock;
            bindings.flow = flow;
            bindings.director = director;
            bindings.deck = deck;
            bindings.inputRouter = router;
            bindings.replayRecorder = recorder;
            bindings.replayController = replay;
            bindings.quiz = ui.quiz;
            bindings.nextTopic = nextTopic;
            bindings.coordinator = coordinator;
            bindings.hitDetector = detector;
            bindings.ballHandler = handler;
            bindings.audioHooks = audioHooks;
            bindings.haptics = haptics;
            bindings.modeSelector = modeSelector;
            bindings.desktopInput = rig.desktop;
            bindings.locomotion = rig.locomotion;
            bindings.hudFollower = ui.follower;
            ui.follower.head = rig.head.transform;
            bindings.xrOrigin = rig.origin;
            bindings.cameraOffset = rig.cameraOffset;
            bindings.headCamera = rig.head;
            bindings.leftController = rig.left;
            bindings.rightController = rig.right;
            bindings.desktopHoldAnchor = rig.desktopHold;
            bindings.rail = laneRail;
            bindings.ruler = ruler;
            bindings.breadcrumbs = crumbs;
            bindings.learnerMarker = learner;
            bindings.correctReveal = reveal;
            bindings.launcher = launcher;
            bindings.socket = socket;
            bindings.ballPool = pool;
            bindings.targetPool = targetPool;
            bindings.missBoundary = miss.transform;
            bindings.level1 = l1;
            bindings.level2 = l2;
            bindings.level3 = l3;
            bindings.levelRoots = new[] { l1.gameObject, l2.gameObject, l3.gameObject };
            bindings.hud = ui.hud;
            bindings.physicsPanel = ui.physics;
            bindings.briefingPanel = ui.briefing;
            bindings.predictionPanel = ui.prediction;
            bindings.evidencePanel = ui.evidence;
            bindings.graph = ui.graph;
            bindings.failurePanel = ui.failure;
            bindings.levelCompletePanel = ui.complete;
            bindings.topicCompletePanel = ui.topic;
            bindings.pausePanel = ui.pause;

            foreach (var c in root.GetComponentsInChildren<Component>(true)) if (c != null) EditorUtility.SetDirty(c);
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, UniformMotionSourceAssetCatalog.ScenePath);
            AssetDatabase.SaveAssets();

            // reports
            string reports = UniformMotionSourceAssetCatalog.Generated + "/ImportReports";
            File.WriteAllText(reports + "/environment_material_remap.txt", MF.RemapReport() + "\nsupplied environment prefabs used:\n" + string.Join("\n", UniformMotionEnvironmentBuilder.UsedSourceAssets));
            File.WriteAllText(reports + "/prefab_report.txt", PF.Report);
            File.WriteAllText(reports + "/variants_table.md", data.table);
            AssetDatabase.Refresh();
            log.AppendLine("scene saved: " + saved + " (" + UniformMotionSourceAssetCatalog.ScenePath + ")");
            LastReport = log.ToString();
            report = LastReport;
            return saved;
        }

        static T Sys<T>(Transform parent, string name) where T : Component { return UI.Node(name, parent, Vector3.zero).AddComponent<T>(); }

        static T Level<T>(Transform parent, string name, UniformMotionLevelDefinition def, Transform[] layouts) where T : UniformMotionLevelControllerBase
        {
            var go = UI.Node(name, parent, Vector3.zero);
            var c = go.AddComponent<T>();
            c.definition = def;
            c.levelRoot = go;
            c.layoutGroups = new[] { layouts[0].gameObject, layouts[1].gameObject, layouts[2].gameObject };
            return c;
        }

        static void ApplyRenderSettings(Light sun)
        {
            RenderSettings.skybox = MF.Sky();
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.76f, 0.93f);
            RenderSettings.ambientEquatorColor = new Color(0.7f, 0.66f, 0.6f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.36f, 0.3f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.85f, 0.96f);
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 330f;
        }

        static UniformGuidedLauncher BuildLauncher(Transform lane, MF.Palette p, out UniformLauncherSocket socket, out UniformPressRelay relay)
        {
            var root = UI.Node("GuidedLauncher", lane, new Vector3(L.Muzzle.x, 0f, L.Muzzle.z)).transform;
            UI.Place("BasePlate", root, MK.Prism(8, 0.3f, 0.06f), p.metal, new Vector3(0f, 0.03f, 0f), Quaternion.identity, Vector3.one, true);
            UI.Place("Pedestal", root, MK.Cylinder, p.woodDark, new Vector3(0f, 0.5f, 0f), Quaternion.identity, new Vector3(0.16f, 0.48f, 0.16f), true);
            UI.Place("Housing", root, MK.RoundedPanel(0.3f, 0.34f, 0.1f, 0.05f), p.wood, new Vector3(0f, 1.03f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one, true);
            UI.Place("HousingTrim", root, MK.RoundedPanel(0.34f, 0.38f, 0.03f, 0.06f), p.woodDark, new Vector3(0f, 0.97f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one, true);
            var socketPoint = UI.Node("SocketPoint", root, new Vector3(0f, L.LaneHeight, 0f)).transform;
            var aim = UI.Node("AimPivot", root, new Vector3(0f, L.LaneHeight, 0f)).transform;
            UI.Place("CradleL", aim, MK.Cube, p.metal, new Vector3(-0.07f, -0.1f, 0.02f), Quaternion.identity, new Vector3(0.02f, 0.03f, 0.2f), true);
            UI.Place("CradleR", aim, MK.Cube, p.metal, new Vector3(0.07f, -0.1f, 0.02f), Quaternion.identity, new Vector3(0.02f, 0.03f, 0.2f), true);
            UI.Place("AimArrow", aim, MK.Arrow(0.13f, 0.35f), MF.Materials().yellow, new Vector3(0f, -0.115f, 0.0f), Quaternion.identity, new Vector3(1f, 1f, 0.3f));
            var glow = UI.Place("SocketGlow", root, MK.Ring(0.13f, 0.21f, 28), p.socketGlow, new Vector3(0f, 1.105f, 0f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one);
            glow.gameObject.SetActive(false);
            var lamp = UI.Place("ReadyLamp", root, MK.Sphere, p.lampIdle, new Vector3(0.1f, 1.05f, -0.16f), Quaternion.identity, Vector3.one * 0.045f);
            var label = UI.Text(root, "Label", "LAUNCHER", new Vector3(-0.03f, 1.03f, -0.185f), new Vector2(0.24f, 0.05f), 0.03f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            label.gameObject.layer = 0;
            var guideGo = UI.Node("GuideLine", root, Vector3.zero);
            var lr = guideGo.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.widthMultiplier = 0.045f;
            lr.textureMode = LineTextureMode.Tile;
            lr.sharedMaterial = p.guidePrediction;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            var head = UI.Place("GuideHead", guideGo.transform, MK.Sphere, MF.Materials().yellow, Vector3.zero, Quaternion.identity, Vector3.one * 0.09f);
            head.gameObject.SetActive(false);
            var guide = guideGo.AddComponent<UniformStraightGuideLine>();
            guide.line = lr;
            guide.headMarker = head.transform;
            guide.observedMaterial = p.guideObserved;
            guide.predictionMaterial = p.guidePrediction;
            var launcher = root.gameObject.AddComponent<UniformGuidedLauncher>();
            launcher.socketPoint = socketPoint;
            launcher.aimPivot = aim;
            launcher.guide = guide;
            launcher.readyLamp = lamp;
            launcher.lampIdle = p.lampIdle;
            launcher.lampReady = p.lampReady;
            socket = root.gameObject.AddComponent<UniformLauncherSocket>();
            socket.launcher = launcher;
            socket.highlight = glow.gameObject;
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.0f, 0f);
            col.size = new Vector3(0.46f, 0.32f, 0.5f);
            col.isTrigger = true;
            relay = root.gameObject.AddComponent<UniformPressRelay>();
            relay.pointerColliders = new Collider[] { col };
            relay.hoverVisual = glow.gameObject;
            PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, PF.GameplayFolder + "/UM_GuidedLauncher.prefab", InteractionMode.AutomatedAction);
            return launcher;
        }

        static UniformBallPool BuildBallPool(Transform lane, GameObject[] ballPrefabs, MF.Palette p, out Transform ghostBall)
        {
            var root = UI.Node("BallPool", lane, Vector3.zero).transform;
            var rack = UI.Node("BallRack", root, new Vector3(-0.72f, 0f, 0.9f)).transform;
            UI.Place("Top", rack, MK.Cube, p.wood, new Vector3(0f, 0.93f, 0f), Quaternion.identity, new Vector3(0.62f, 0.05f, 0.26f), true);
            for (int i = 0; i < 4; i++)
                UI.Place("Leg_" + i, rack, MK.Cube, p.woodDark, new Vector3((i % 2 == 0 ? -1f : 1f) * 0.27f, 0.45f, (i < 2 ? -1f : 1f) * 0.1f), Quaternion.identity, new Vector3(0.05f, 0.9f, 0.05f), true);
            var pool = root.gameObject.AddComponent<UniformBallPool>();
            string[] names = { "1", "2", "3" };
            Color[] colors = { MF.Hex(0xE2352B), MF.Hex(0x2463D8), MF.Hex(0xF5C518) };
            for (int i = 0; i < 3; i++)
            {
                float x = -0.19f + i * 0.19f;
                UI.Place("Cup_" + i, rack, MK.Prism(10, 0.075f, 0.06f), p.rackCup, new Vector3(x, 0.985f, 0f), Quaternion.identity, Vector3.one, true);
                var anchor = UI.Node("Anchor_" + i, rack, new Vector3(x, 1.06f, 0f)).transform;
                pool.rackAnchors[i] = anchor;
                var tag = UI.Text(rack, "CupLabel_" + i, "L" + names[i], new Vector3(x, 0.93f, -0.135f), new Vector2(0.15f, 0.05f), 0.035f, colors[i], TextAlignmentOptions.Center, FontStyles.Bold);
                tag.gameObject.layer = 0;
                var ball = PF.Instantiate(ballPrefabs[i], anchor, ballPrefabs[i].name);
                var gb = ball.GetComponent<UniformGuidedBall>();
                gb.SetFlightParent(root);
                pool.balls[i] = gb;
            }
            var ghost = UI.Place("GhostBall", root, MK.Sphere, p.ghost, L.Muzzle, Quaternion.identity, Vector3.one * (L.BallRadius * 2f));
            ghost.gameObject.SetActive(false);
            ghostBall = ghost.transform;
            return pool;
        }

        static UniformPredictionMarker Marker(Transform lane, GameObject facePrefab, string name, UniformTargetVisualState style, string caption, Color color)
        {
            var go = PF.Instantiate(facePrefab, lane, name);
            go.transform.position = new Vector3(0f, L.LaneHeight, L.RailDepth);
            var marker = go.AddComponent<UniformPredictionMarker>();
            marker.view = go.GetComponent<UniformTargetView>();
            marker.style = style;
            marker.caption = caption;
            marker.label = UI.Text(go.transform, "Label", caption, new Vector3(0f, 0.86f, -0.1f), new Vector2(2.2f, 0.5f), 0.15f, color, TextAlignmentOptions.Center, FontStyles.Bold, true);
            marker.label.gameObject.layer = 0;
            go.SetActive(false);
            return marker;
        }

        static UniformTimeBreadcrumbs BuildBreadcrumbs(Transform lane, GameObject footprintPrefab, MF.Palette p)
        {
            var root = UI.Node("TimeBreadcrumbs", lane, Vector3.zero);
            var crumbs = root.AddComponent<UniformTimeBreadcrumbs>();
            const int fp = 10, dots = 16;
            crumbs.footprints = new UniformTargetView[fp];
            crumbs.footprintLabels = new TextMeshPro[fp];
            for (int i = 0; i < fp; i++)
            {
                var f = PF.Instantiate(footprintPrefab, root.transform, "Footprint_" + i);
                crumbs.footprints[i] = f.GetComponent<UniformTargetView>();
                crumbs.footprints[i].SetState(UniformTargetVisualState.Hidden);
                var lbl = UI.Text(root.transform, "FootprintLabel_" + i, UniformTimeBreadcrumbs.SecondsLabel(i), Vector3.zero, new Vector2(0.9f, 0.3f), 0.2f, UI.Cyan, TextAlignmentOptions.Center, FontStyles.Bold, true);
                lbl.gameObject.layer = 0;
                lbl.gameObject.SetActive(false);
                crumbs.footprintLabels[i] = lbl;
            }
            crumbs.dots = new Transform[dots];
            crumbs.dotLabels = new TextMeshPro[dots];
            for (int i = 0; i < dots; i++)
            {
                var d = UI.Place("Dot_" + i, root.transform, MK.Sphere, MF.Materials().cyan, Vector3.zero, Quaternion.identity, Vector3.one * 0.07f);
                d.gameObject.SetActive(false);
                crumbs.dots[i] = d.transform;
                var lbl = UI.Text(root.transform, "DotLabel_" + i, UniformTimeBreadcrumbs.SecondsLabel(i), Vector3.zero, new Vector2(0.5f, 0.2f), 0.11f, UI.Cyan, TextAlignmentOptions.Center, FontStyles.Bold, true);
                lbl.gameObject.layer = 0;
                lbl.gameObject.SetActive(false);
                crumbs.dotLabels[i] = lbl;
            }
            crumbs.labelOffset = new Vector3(0f, 0.68f, -0.12f);
            return crumbs;
        }
    }
}