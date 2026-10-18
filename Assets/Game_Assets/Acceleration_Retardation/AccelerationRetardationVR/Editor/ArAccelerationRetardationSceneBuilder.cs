using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>
    /// Builds AccelerationRetardation_Root in the target scene only. Idempotent: the root is replaced, the existing Main Camera and
    /// Directional Light are reused, and there is never more than one camera, AudioListener or EventSystem. Mutations use Undo.
    /// </summary>
    public static class ArAccelerationRetardationSceneBuilder
    {
        public const string RootName = "AccelerationRetardation_Root";
        public const float DesignEyeHeight = 1.7f;
        public const float LaunchPitch = -2f;
        public const float LandingPitch = -2f;
        public const float DesktopFieldOfView = 80f;

        static T Load<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) throw new System.InvalidOperationException("missing asset: " + path + " (run 02 Build Data and Prefabs first)");
            return a;
        }

        static GameObject Inst(string path, Transform parent, string name, Vector3 pos)
        {
            var prefab = Load<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go;
        }

        static T Child<T>(Component c, string path) where T : Component
        {
            var t = c.transform.Find(path);
            if (t == null) throw new System.InvalidOperationException("missing child " + path + " under " + c.name);
            return t.GetComponent<T>();
        }

        static InputActionProperty Action(string name, string binding, string control)
        {
            return new InputActionProperty(new InputAction(name, InputActionType.Value, binding, expectedControlType: control));
        }

        static void Tracked(GameObject go, string device)
        {
            var tpd = go.GetComponent<TrackedPoseDriver>() ?? go.AddComponent<TrackedPoseDriver>();
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            bool hmd = device == "HMD";
            tpd.positionInput = Action(go.name + " Position", hmd ? "<XRHMD>/centerEyePosition" : "<XRController>{" + device + "}/devicePosition", "Vector3");
            tpd.rotationInput = Action(go.name + " Rotation", hmd ? "<XRHMD>/centerEyeRotation" : "<XRController>{" + device + "}/deviceRotation", "Quaternion");
            tpd.trackingStateInput = Action(go.name + " Tracking State", hmd ? "<XRHMD>/trackingState" : "<XRController>{" + device + "}/trackingState", "Integer");
        }

        sealed class TeleportSpec { public string Name; public Vector3 Pos; }
        static readonly TeleportSpec[] TeleportSpecs =
        {
            new TeleportSpec { Name = "CONSOLE", Pos = new Vector3(0f, 0.02f, 0f) },
            new TeleportSpec { Name = "LEFT DECK", Pos = new Vector3(-3.6f, 0.02f, -0.6f) },
            new TeleportSpec { Name = "RIGHT DECK", Pos = new Vector3(3.6f, 0.02f, -0.6f) },
            new TeleportSpec { Name = "BACK DECK", Pos = new Vector3(0f, 0.02f, -2.8f) },
            new TeleportSpec { Name = "SIDE VIEW", Pos = new Vector3(2.4f, 0.02f, -2.0f) }
        };

        static ArTeleportPoint BuildTeleportPoint(Transform parent, string name, Vector3 local)
        {
            var g = ArEditorKit.Node("Teleport_" + name.Replace(" ", string.Empty), parent, local);
            var t = g.transform;
            var ringMesh = ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Cylinder("ArTp_Ring", 0.46f, 0.01f, 28, true, true, true));
            var discMesh = ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Cylinder("ArTp_Disc", 0.40f, 0.012f, 28, true, true, true));
            var ring = ArEditorKit.Place("Ring", t, ringMesh, ArMaterialLibraryBuilder.M("uiCyan"), Vector3.zero);
            var disc = ArEditorKit.Place("Disc", t, discMesh, ArMaterialLibraryBuilder.M("ghost"), new Vector3(0f, 0.004f, 0f));
            ring.shadowCastingMode = ShadowCastingMode.Off; disc.shadowCastingMode = ShadowCastingMode.Off;
            var col = g.AddComponent<BoxCollider>();
            col.isTrigger = true; col.size = new Vector3(0.95f, 0.5f, 0.95f); col.center = new Vector3(0f, 0.2f, 0f);
            var canvas = ArEditorKit.Panel("Label", t, new Vector2(1.4f, 0.3f), 1000f, new Vector3(0f, 0.016f, 0.62f), Quaternion.Euler(90f, 0f, 0f));
            ArEditorKit.Text(canvas.transform, "Text", name, 90f, ArEditorKit.Cyan, Vector2.zero, new Vector2(1400f, 300f), TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold);
            var tp = g.AddComponent<ArTeleportPoint>();
            tp.discRenderer = disc; tp.ringRenderer = ring; tp.pointName = name;
            return tp;
        }

        /// <summary>A horizontal bar across the launch view with a label at its right end. Placed at a mission height at run time.</summary>
        static ArTargetMarker BuildMarker(string name, Transform parent, Vector3 padAnchor, string prefix, string material, Color labelColor)
        {
            var g = ArEditorKit.Node(name, parent, new Vector3(padAnchor.x, padAnchor.y, padAnchor.z - 4f));
            var bar = ArEditorKit.Place("Bar", g.transform, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Box("ArMarker_Bar", new Vector3(26f, 0.7f, 0.5f))), ArMaterialLibraryBuilder.M(material), Vector3.zero);
            bar.shadowCastingMode = ShadowCastingMode.Off;
            var canvas = ArEditorKit.Panel("Label", g.transform, new Vector2(12f, 2.4f), 100f, new Vector3(0f, 2.4f, -0.5f), Quaternion.identity);
            var text = ArEditorKit.Text(canvas.transform, "Text", prefix, 150f, labelColor, Vector2.zero, new Vector2(1200f, 240f), TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold);
            var m = g.AddComponent<ArTargetMarker>();
            m.label = text; m.prefix = prefix;
            return m;
        }

        public sealed class BuildInfo
        {
            public int Objects;
            public bool Ok;
        }

        public static BuildInfo Build()
        {
            // 1) open the target scene FIRST (opening later would unload assets loaded earlier)
            var scene = EditorSceneManager.OpenScene(ArEditorPaths.ScenePath, OpenSceneMode.Single);

            // 2) assets
            ArMaterialLibraryBuilder.ResetCache();
            var catalog = Load<ArRocketMissionCatalog>(ArEditorPaths.CatalogAsset);
            var accessibility = Load<ArAccessibilitySettings>(ArEditorPaths.AccessibilityAsset);
            Load<GameObject>(ArEditorPaths.PrefabsRocket + "/" + ArRocketPrefabAssembler.LaunchPrefabName);

            // 3) keep the existing camera and light, replace the old root
            var cam = Object.FindAnyObjectByType<Camera>(FindObjectsInactive.Include);
            var sun = Object.FindAnyObjectByType<Light>(FindObjectsInactive.Include);
            GameObject camGo = cam != null ? cam.gameObject : new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            GameObject sunGo = sun != null ? sun.gameObject : new GameObject("Directional Light", typeof(Light));
            camGo.transform.SetParent(null, true);
            sunGo.transform.SetParent(null, true);
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go == camGo || go == sunGo) continue;
                if (go.name == RootName || go.name == "EventSystem") Undo.DestroyObjectImmediate(go);
            }
            foreach (var extra in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) if (extra.gameObject != camGo) Undo.DestroyObjectImmediate(extra.gameObject);
            foreach (var extra in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include)) if (extra.gameObject != camGo) Object.DestroyImmediate(extra);

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build Acceleration & Retardation");
            Transform R = root.transform;

            // ---------------------------------------------------------------- Environment
            var env = ArEditorKit.Node("Environment", R, Vector3.zero).transform;
            Inst(ArEditorPaths.PrefabsEnvironment + "/" + ArLaunchSiteOptimizer.EnvironmentPrefabName, env, "ImportedLaunchComplex_Optimized", Vector3.zero);
            Inst(ArEditorPaths.PrefabsEnvironment + "/" + ArProceduralPrefabBuilder.BackdropPrefab, env, "ProceduralBackdrop", Vector3.zero);
            Inst(ArEditorPaths.PrefabsEnvironment + "/" + ArProceduralPrefabBuilder.LaunchBunkerPrefab, env, "LaunchBunker", new Vector3(ArProceduralPrefabBuilder.LaunchSeatFloor.x, 0f, ArProceduralPrefabBuilder.LaunchSeatFloor.z));
            Inst(ArEditorPaths.PrefabsEnvironment + "/" + ArProceduralPrefabBuilder.LandingBunkerPrefab, env, "LandingBunker", new Vector3(ArProceduralPrefabBuilder.LandingSeatFloor.x, 0f, ArProceduralPrefabBuilder.LandingSeatFloor.z));
            var launchSeat = ArEditorKit.Node("LaunchSeat", env, ArProceduralPrefabBuilder.LaunchSeatFloor).transform;
            var landingSeat = ArEditorKit.Node("LandingSeat", env, ArProceduralPrefabBuilder.LandingSeatFloor).transform;

            var launchZone = ArEditorKit.Node("LaunchZone", env, Vector3.zero).transform;
            var launchPadAnchor = ArEditorKit.Node("LaunchPadAnchor", launchZone, ArProceduralPrefabBuilder.LaunchPadAnchor).transform;
            var mount = Inst(ArEditorPaths.PrefabsEnvironment + "/" + ArLaunchSiteOptimizer.MountPrefabName, launchZone, "LaunchMount", new Vector3(0f, 0.18f, 8f));
            var launchRocket = Inst(ArEditorPaths.PrefabsRocket + "/" + ArRocketPrefabAssembler.LaunchPrefabName, launchZone, "LaunchRocket", ArProceduralPrefabBuilder.LaunchPadAnchor);
            var launchFx = Inst(ArEditorPaths.PrefabsRocket + "/" + ArProceduralPrefabBuilder.LaunchFxPrefab, launchZone, "LaunchFX", ArProceduralPrefabBuilder.LaunchPadAnchor);
            var site = launchZone.gameObject.AddComponent<ArLaunchSiteView>();
            var targetMarker = BuildMarker("TargetMarker", launchZone, ArProceduralPrefabBuilder.LaunchPadAnchor, "TARGET", "uiCyan", ArEditorKit.Cyan);
            var hoverMarker = BuildMarker("HoverMarker", launchZone, ArProceduralPrefabBuilder.LaunchPadAnchor, "HOVER", "uiYellow", ArEditorKit.Yellow);
            var clamps = new List<Transform>();
            foreach (var l in new[] { "a", "b", "c", "d" }) { var t = mount.transform.Find("ClampPivot_" + l); if (t != null) clamps.Add(t); }
            site.clampGroups = clamps.ToArray();

            var landingZone = ArEditorKit.Node("LandingZone", env, Vector3.zero).transform;
            var landingPadAnchor = ArEditorKit.Node("LandingPadAnchor", landingZone, ArProceduralPrefabBuilder.LandingPadAnchor).transform;
            var field = Inst(ArEditorPaths.PrefabsEnvironment + "/" + ArProceduralPrefabBuilder.LandingFieldPrefab, landingZone, "LandingField", Vector3.zero);
            var landingRocket = Inst(ArEditorPaths.PrefabsRocket + "/" + ArRocketPrefabAssembler.LandingPrefabName, landingZone, "LandingRocket", ArProceduralPrefabBuilder.LandingPadAnchor);
            landingRocket.transform.localScale = Vector3.one * 0.6f;
            var landingFx = Inst(ArEditorPaths.PrefabsRocket + "/" + ArProceduralPrefabBuilder.LandingFxPrefab, landingZone, "LandingFX", ArProceduralPrefabBuilder.LandingPadAnchor);
            var padView = field.GetComponent<ArLandingPadView>();

            // ---------------------------------------------------------------- Lighting
            var lighting = ArEditorKit.Node("Lighting", R, Vector3.zero).transform;
            sunGo.name = "DirectionalLight";
            sunGo.transform.SetParent(lighting, true);
            var sunLight = sunGo.GetComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowStrength = 0.85f;
            var launchLighting = ArEditorKit.Node("LaunchLighting", lighting, Vector3.zero);
            var landingLighting = ArEditorKit.Node("LandingLighting", lighting, Vector3.zero);
            foreach (var m in new[] { new Vector3(160f, 11f, -22f), new Vector3(240f, 11f, -22f), new Vector3(160f, 11f, 44f), new Vector3(240f, 11f, 44f) })
            {
                var lg = ArEditorKit.Node("FloodLight", landingLighting.transform, m);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.range = 45f; l.intensity = 1.6f; l.color = new Color(1f, 0.82f, 0.55f); l.shadows = LightShadows.None;
            }
            landingLighting.SetActive(false);

            // ---------------------------------------------------------------- PlayerStation
            var station = ArEditorKit.Node("PlayerStation", R, ArProceduralPrefabBuilder.LaunchSeatFloor).transform;
            var origin = ArEditorKit.Node("XR Origin", station, Vector3.zero);
            var offset = ArEditorKit.Node("Camera Offset", origin.transform, Vector3.zero);
            var lookPivot = ArEditorKit.Node("Look Pivot (desktop)", offset.transform, new Vector3(0f, DesignEyeHeight, 0f));
            camGo.name = "Main Camera";
            camGo.tag = "MainCamera";
            foreach (Transform ch in new List<Transform>(camGo.GetComponentsInChildren<Transform>(true))) { if (ch != camGo.transform) Object.DestroyImmediate(ch.gameObject); }
            camGo.transform.SetParent(lookPivot.transform, false);
            camGo.transform.localPosition = Vector3.zero; camGo.transform.localRotation = Quaternion.identity;
            var camera = camGo.GetComponent<Camera>();
            if (camGo.GetComponent<AudioListener>() == null) camGo.AddComponent<AudioListener>();
            camera.nearClipPlane = 0.05f; camera.farClipPlane = 2500f; camera.fieldOfView = DesktopFieldOfView;
            camera.clearFlags = CameraClearFlags.Skybox;
            var camData = camera.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = false; camData.antialiasing = AntialiasingMode.None;
            Tracked(camGo, "HMD");
            var xr = origin.AddComponent<XROrigin>();
            xr.Camera = camera; xr.CameraFloorOffsetObject = offset;
            xr.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            xr.CameraYOffset = 0f;
            var leftCtl = ArEditorKit.Node("Left Controller", origin.transform, new Vector3(-0.3f, 1.0f, 0.4f));
            var rightCtl = ArEditorKit.Node("Right Controller", origin.transform, new Vector3(0.3f, 1.0f, 0.4f));
            Tracked(leftCtl, "LeftHand"); Tracked(rightCtl, "RightHand");
            var rays = new LineRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                var rg = ArEditorKit.Node(i == 0 ? "LeftRay" : "RightRay", origin.transform, Vector3.zero);
                var lr = rg.AddComponent<LineRenderer>();
                lr.positionCount = 2; lr.useWorldSpace = true; lr.widthMultiplier = 0.006f; lr.sharedMaterial = ArMaterialLibraryBuilder.M("ray");
                lr.shadowCastingMode = ShadowCastingMode.Off; lr.enabled = false;
                rays[i] = lr;
            }
            var desktopRig = ArEditorKit.Node("Desktop Fallback Rig", station, Vector3.zero);
            var tpRoot = ArEditorKit.Node("TeleportPoints", station, Vector3.zero).transform;
            var teleportPoints = new List<ArTeleportPoint>();
            foreach (var spec in TeleportSpecs) teleportPoints.Add(BuildTeleportPoint(tpRoot, spec.Name, spec.Pos));
            var comfortFrame = ArEditorKit.Node("ComfortReferenceFrame", station, new Vector3(0f, DesignEyeHeight, 0f)).transform;
            // fade box around the head
            var fadeBox = ArEditorKit.Place("FadeBox", camGo.transform, ArEditorKit.SaveMesh(ArProceduralPrimitiveFactory.Box("ArFx_FadeBox", new Vector3(3f, 3f, 3f))), ArMaterialLibraryBuilder.M("fade"), Vector3.zero, Quaternion.identity, Vector3.one);
            fadeBox.enabled = false; fadeBox.shadowCastingMode = ShadowCastingMode.Off; fadeBox.receiveShadows = false;

            // ---------------------------------------------------------------- ControlConsole and WorldUI
            var console = Inst(ArEditorPaths.PrefabsInteraction + "/" + ArConsolePrefabBuilder.PrefabName, R, "ControlConsole", ArProceduralPrefabBuilder.LaunchSeatFloor);
            var worldUi = Inst(ArEditorPaths.PrefabsUI + "/" + ArWorldUiPrefabBuilder.PrefabName, R, "WorldUI", ArProceduralPrefabBuilder.LaunchSeatFloor);
            var freeUi = Inst(ArEditorPaths.PrefabsUI + "/" + ArFreePlayUiBuilder.PrefabName, R, "FreePlayUI", ArProceduralPrefabBuilder.LaunchSeatFloor);
            var fp = freeUi.GetComponent<ArFreePlayUiRefs>();
            var ui = worldUi.GetComponent<ArWorldUiRefs>();
            var consoleView = console.GetComponent<ArConsoleView>();
            var hands = console.GetComponent<ArProceduralHandView>();

            // ---------------------------------------------------------------- Systems
            var systems = ArEditorKit.Node("Systems", R, Vector3.zero).transform;
            var clockGo = ArEditorKit.Node("SimulationClock", systems, Vector3.zero);
            var clock = clockGo.AddComponent<ArSimulationClock>();
            var recGo = ArEditorKit.Node("TelemetryRecorder", systems, Vector3.zero);
            var recorder = recGo.AddComponent<ArTelemetryRecorder>();
            var simGo = ArEditorKit.Node("RocketSimulation", systems, Vector3.zero);
            var sim = simGo.AddComponent<ArRocketSimulationController>();
            sim.clock = clock; sim.recorder = recorder;
            var statesGo = ArEditorKit.Node("GameStateMachine", systems, Vector3.zero);
            var states = statesGo.AddComponent<ArRocketGameStateMachine>();
            var explosionGo = Inst(ArEditorPaths.PrefabsRocket + "/" + ArExplosionFxBuilder.PrefabName, systems, "ExplosionFX", Vector3.zero);
            var explosion = explosionGo.GetComponent<ArExplosionEffect>();
            explosion.settings = accessibility;
            var loco = ArEditorKit.Node("PlayerLocomotion", systems, Vector3.zero).AddComponent<ArPlayerLocomotion>();
            var gatewayGo = ArEditorKit.Node("NextTopicGateway", systems, Vector3.zero);
            var gateway = gatewayGo.AddComponent<ArNextTopicGateway>();
            var routerGo = ArEditorKit.Node("InputRouter", systems, Vector3.zero);
            var router = routerGo.AddComponent<ArControlInputRouter>();
            var rayInteractor = routerGo.AddComponent<ArControllerRayInteractor>();
            var xrBridge = desktopRig.AddComponent<ArXRInputBridge>();
            var desktopBridge = desktopRig.AddComponent<ArDesktopInputBridge>();
            var audioGo = ArEditorKit.Node("ProceduralAudio", systems, Vector3.zero);
            var audioSvc = audioGo.AddComponent<ArProceduralAudioService>();
            var haptics = audioGo.AddComponent<ArHapticFeedbackService>();
            var envCtl = ArEditorKit.Node("EnvironmentController", systems, Vector3.zero).AddComponent<ArMissionEnvironmentController>();
            var rocketViewGo = ArEditorKit.Node("RocketView", systems, Vector3.zero);
            var rocketView = rocketViewGo.AddComponent<ArRocketView>();
            var effects = ArEditorKit.Node("RocketEffects", systems, Vector3.zero).AddComponent<ArRocketEffectsView>();
            foreach (var oldFader in camGo.GetComponents<ArScreenFader>()) Object.DestroyImmediate(oldFader);   // the camera is reused: never stack faders
            var fader = camGo.AddComponent<ArScreenFader>();
            var directorGo = ArEditorKit.Node("LevelDirector", systems, Vector3.zero);
            var director = directorGo.AddComponent<ArFreePlayDirector>();
            var bootGo = ArEditorKit.Node("GameBootstrap", systems, Vector3.zero);
            var boot = bootGo.AddComponent<ArRocketGameBootstrap>();

            // EventSystem (exactly one)
            var esGo = new GameObject("EventSystem", typeof(EventSystem));
            esGo.transform.SetParent(systems, false);
            var uiModule = esGo.AddComponent<InputSystemUIInputModule>();
            try { uiModule.AssignDefaultActions(); }
            catch (System.InvalidOperationException e) { Debug.LogWarning("[Acceleration] default UI actions could not be assigned in this editor context: " + e.Message); }

            // ---------------------------------------------------------------- wiring: input
            var dial = Child<ArVelocityDial>(consoleView, "VelocityDial");
            var brake = Child<ArLeverInteractable>(consoleView, "BrakeLever");
            var stick = Child<ArAlignmentStickInteractable>(consoleView, "AlignmentStick");
            router.throttleLever = null; router.brakeLever = brake; router.alignmentStick = stick; router.settings = accessibility;
            haptics.settings = accessibility;
            dial.haptics = haptics; brake.haptics = haptics; stick.haptics = haptics;
            foreach (var b in freeUi.GetComponentsInChildren<ArPushButtonInteractable>(true)) b.haptics = haptics;
            foreach (var b in worldUi.GetComponentsInChildren<ArPushButtonInteractable>(true)) b.haptics = haptics;
            foreach (var b in console.GetComponentsInChildren<ArPushButtonInteractable>(true)) b.haptics = haptics;
            rayInteractor.router = router; rayInteractor.levers = new[] { brake }; rayInteractor.locomotion = loco; rayInteractor.consoleRoot = console.transform; rayInteractor.stick = stick; rayInteractor.xrRayLines = rays;
            xrBridge.router = router; xrBridge.leftController = leftCtl.transform; xrBridge.rightController = rightCtl.transform;
            desktopBridge.router = router; desktopBridge.viewCamera = camera; desktopBridge.lookPivot = lookPivot.transform; desktopBridge.startPitch = LaunchPitch; desktopBridge.eyeHeight = DesignEyeHeight;
            consoleView.router = router;
            loco.origin = origin.transform; loco.cameraTransform = camGo.transform; loco.station = station; loco.router = router; loco.settings = accessibility; loco.teleportPoints = teleportPoints.ToArray();
            foreach (var tp in teleportPoints) tp.locomotion = loco;
            hands.router = router; hands.leftController = leftCtl.transform; hands.rightController = rightCtl.transform;

            // ---------------------------------------------------------------- wiring: presentation
            rocketView.simulation = sim; rocketView.launchRocket = launchRocket; rocketView.landingRocket = landingRocket;
            rocketView.launchPadAnchor = launchPadAnchor; rocketView.landingPadAnchor = landingPadAnchor;
            effects.simulation = sim; effects.router = router; effects.rocketView = rocketView; effects.settings = accessibility;
            effects.launchFlame = launchFx.transform.Find("Flame").GetComponent<ParticleSystem>();
            effects.boosterFlames = new[] { launchFx.transform.Find("BoosterFlameL").GetComponent<ParticleSystem>(), launchFx.transform.Find("BoosterFlameR").GetComponent<ParticleSystem>() };
            effects.launchSmoke = launchFx.transform.Find("Smoke").GetComponent<ParticleSystem>();
            effects.padDust = launchFx.transform.Find("PadDust").GetComponent<ParticleSystem>();
            effects.landingFlame = landingFx.transform.Find("LandingFlame").GetComponent<ParticleSystem>();
            effects.landingDust = landingFx.transform.Find("LandingDust").GetComponent<ParticleSystem>();
            padView.simulation = sim;
            fader.fadeRenderer = fadeBox; fader.SetAlpha(0f);
            loco.fader = fader;

            envCtl.sun = sunLight;
            envCtl.dayMode = new ArMissionEnvironmentController.LightingMode
            {
                skybox = ArMaterialLibraryBuilder.Skybox(true), sunColor = new Color(1f, 0.96f, 0.88f), sunIntensity = 1.25f, sunEuler = new Vector3(48f, -28f, 0f),
                ambientSky = new Color(0.62f, 0.72f, 0.92f), ambientEquator = new Color(0.6f, 0.6f, 0.56f), ambientGround = new Color(0.38f, 0.36f, 0.3f),
                fogColor = new Color(0.72f, 0.82f, 0.94f), fogDensity = 0.0006f, enableObjects = new[] { launchLighting }
            };
            envCtl.duskMode = new ArMissionEnvironmentController.LightingMode
            {
                skybox = ArMaterialLibraryBuilder.Skybox(false), sunColor = new Color(1f, 0.64f, 0.4f), sunIntensity = 1.05f, sunEuler = new Vector3(11f, 28f, 0f),
                ambientSky = new Color(0.56f, 0.46f, 0.62f), ambientEquator = new Color(0.68f, 0.46f, 0.4f), ambientGround = new Color(0.32f, 0.26f, 0.26f),
                fogColor = new Color(0.86f, 0.6f, 0.56f), fogDensity = 0.0011f, enableObjects = new[] { landingLighting }
            };
            envCtl.stationParts = new[] { station, console.transform, worldUi.transform, freeUi.transform };
            envCtl.launchSeat = launchSeat; envCtl.landingSeat = landingSeat;
            envCtl.fader = fader; envCtl.desktop = desktopBridge; envCtl.board = ui.board;
            envCtl.launchPitch = LaunchPitch; envCtl.landingPitch = LandingPitch;

            // ---------------------------------------------------------------- wiring: UI + director
            ui.hud.simulation = sim; ui.hud.settings = accessibility;
            ui.consoleGraph.recorder = recorder; ui.boardGraph.recorder = recorder;
            ui.comfort.settings = accessibility;
            foreach (var bb in worldUi.GetComponentsInChildren<ArWorldSpaceBillboard>(true)) { bb.target = camGo.transform; }

            director.catalog = catalog;
            director.states = states; director.sim = sim; director.router = router; director.gateway = gateway;
            director.locomotion = loco; director.explosion = explosion; director.targetMarker = targetMarker; director.hoverMarker = hoverMarker;
            director.audioService = audioSvc; director.haptics = haptics; director.desktop = desktopBridge;
            director.rocketView = rocketView; director.effects = effects; director.launchSite = site; director.environment = envCtl; director.console = consoleView;
            director.hud = ui.hud; director.boardGraph = ui.boardGraph; director.consoleGraph = ui.consoleGraph; director.board = ui.board;
            director.card = fp.card; director.rescue = fp.rescue; director.message = fp.message; director.comfortPanel = ui.comfort; director.pausePanel = ui.pause;
            director.xrOrigin = origin.transform; director.cameraTransform = camGo.transform; director.comfortFrame = comfortFrame;
            audioSvc.settings = accessibility; audioSvc.captions = ui.hud; audioSvc.simulation = sim; audioSvc.router = router; audioSvc.effects = effects;
            boot.director = director; boot.defaultSettings = accessibility; boot.autoStart = true;

            // starting state: daytime launch yard, station at the launch seat
            envCtl.ApplyMode(false, false);
            foreach (var p in new ArPanelBase[] { fp.card, fp.rescue, fp.message, ui.comfort, ui.pause }) p.panelRoot.SetActive(false);
            fp.card.panelRoot.SetActive(true);
            targetMarker.gameObject.SetActive(false); hoverMarker.gameObject.SetActive(false);
            consoleView.ApplyLayout(false);

            // keep only the generated meshes as assets, never as loose scene meshes
            EditorUtility.SetDirty(root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ArEditorPaths.ScenePath);

            // Build Settings: append (never remove or reorder)
            AppendToBuildSettings(ArEditorPaths.ScenePath);

            int count = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) count++;
            return new BuildInfo { Objects = count, Ok = true };
        }

        /// <summary>Adds the scene at the end of the Editor Build Settings list unless it is already present.</summary>
        public static bool AppendToBuildSettings(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list) if (s.path == scenePath) return false;
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            return true;
        }
    }
}
