using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using P = TeachingAndLearning.VelocityVR.EditorTools.VelocityProceduralEnvironmentBuilder;
using Object = UnityEngine.Object;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>
    /// Idempotently constructs and wires the required hierarchy in Assets/Scenes/Velocity.unity. Every rebuild
    /// removes the previous Velocity_Root (keeping the scene's original Main Camera and Directional Light),
    /// regenerates data/prefabs and wires all references explicitly.
    /// </summary>
    public static class VelocitySceneAssembler
    {
        public const string StationFbx = VelocityLayout.SourceRoot + "/Railway_station/source/Bakinskiy zheleznodorozhnyy vokzal.fbx";
        public const string StationAtlas = VelocityLayout.SourceRoot + "/Railway_station/textures/AZE_BAKU_BAKINSKIY-ZD-VOKZAL_S.png";
        public const float StationWidth = 15f;
        public const float StationYaw = 180f;
        static readonly List<string> log = new List<string>();

        [MenuItem("Tools/Velocity VR/Build Scene (import models + assemble)")]
        public static void BuildFromMenu() { Build(true); }

        [MenuItem("Tools/Velocity VR/Assemble Scene Only")]
        public static void AssembleFromMenu() { Build(false); }

        /// <summary>Batch entry: -executeMethod TeachingAndLearning.VelocityVR.EditorTools.VelocitySceneAssembler.BatchBuild [-velocitySkipImport]</summary>
        public static void BatchBuild()
        {
            bool skip = Environment.GetCommandLineArgs().Contains("-velocitySkipImport");
            try
            {
                Build(!skip);
                var report = VelocitySceneValidator.Validate(true);
                EditorApplication.Exit(report.errors.Count == 0 ? 0 : 2);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static void Note(string s) { log.Add(s); Debug.Log("[Velocity Build] " + s); }

        public static void Build(bool importModels)
        {
            log.Clear();
            // Open the scene first: opening a scene in Single mode unloads assets loaded earlier, which would leave
            // stale references to freshly created data assets and materials.
            var scene = EditorSceneManager.OpenScene(VelocityLayout.ScenePath, OpenSceneMode.Single);
            P.ResetCaches();
            VelocityAssetFactory.EnsureAllFolders();
            string trainPrefabPath = VelocityAssetFactory.Generated + "/Prefabs/Velocity_TrainBase.prefab";
            if (importModels || AssetDatabase.LoadAssetAtPath<GameObject>(trainPrefabPath) == null)
                Note("GLB import:\n" + VelocityGlbImportWindow.ImportAll());
            var data = VelocityLevelDataFactory.CreateAll();
            var palette = P.Materials();
            VelocityAssetFactory.Font();

            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(StationAtlas);
            var stationMat = VelocityAssetFactory.Textured("Velocity_StationAtlas", atlas, Color.white);
            var station = VelocityModelNormalizer.BuildStationWrapper(StationFbx, stationMat, StationWidth, StationYaw);
            var trainBase = AssetDatabase.LoadAssetAtPath<GameObject>(trainPrefabPath);
            var trains = VelocityTrainFactory.Build(trainBase, data.tuning, palette);
            data.tuning.trainLengthMetres = trains.modelBounds.size.z;
            EditorUtility.SetDirty(data.tuning);
            Note("Train model bounds (m): " + trains.modelBounds.size.ToString("F3"));
            var trackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VelocityAssetFactory.Generated + "/Prefabs/Velocity_Track1Straight.prefab");
            var turnoutPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VelocityAssetFactory.Generated + "/Prefabs/Velocity_TrackTurnout.prefab");
            var trackProbe = (GameObject)PrefabUtility.InstantiatePrefab(trackPrefab);
            var trackBounds = VelocityModelNormalizer.RendererBounds(trackProbe);
            Object.DestroyImmediate(trackProbe);
            Note("Track_1 straight piece bounds (m): " + trackBounds.size.ToString("F3"));

            string rtPath = VelocityAssetFactory.Generated + "/RenderTextures/Velocity_MonitorFeed.renderTexture";
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
            if (rt == null)
            {
                rt = new RenderTexture(1280, 720, 24) { name = "Velocity_MonitorFeed", antiAliasing = 2 };
                AssetDatabase.CreateAsset(rt, rtPath);
            }
            else if (rt.width != 1280)
            {
                // The monitor is now a big central screen: sharper feed.
                rt.Release(); rt.width = 1280; rt.height = 720; rt.antiAliasing = 2; EditorUtility.SetDirty(rt);
            }
            var monitorMat = VelocityAssetFactory.Monitor("Velocity_MonitorScreen", rt);
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(VelocityAssetFactory.Root + "/Input/VelocityControls.inputactions");
            AssetDatabase.SaveAssets();

            GameObject camera = null, light = null;
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name != "Velocity_Root") continue;
                var c = go.transform.Find("Player/XROrigin/CameraOffset/Main Camera");
                if (c != null) c.SetParent(null, true);
                var l = go.transform.Find("SharedEnvironment/Lighting/Directional Light");
                if (l != null) l.SetParent(null, true);
                Object.DestroyImmediate(go);
            }
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name == "Main Camera" && camera == null) camera = go;
                else if (go.name == "Directional Light" && light == null) light = go;
            }
            if (camera != null)
                foreach (var comp in camera.GetComponents<Component>())
                    if (!(comp is Transform) && !(comp is Camera) && !(comp is AudioListener) && !(comp is UniversalAdditionalCameraData)) Object.DestroyImmediate(comp);

            var root = new GameObject("Velocity_Root");
            var systems = Child(root.transform, "Systems");
            var player = Child(root.transform, "Player");
            var shared = Child(root.transform, "SharedEnvironment");
            var levelsRoot = Child(root.transform, "LevelRoots");
            var trainsRoot = Child(root.transform, "Trains");
            var interactions = Child(root.transform, "Interactions");
            var camerasRoot = Child(root.transform, "Cameras");
            var ui = Child(root.transform, "UI");

            // ---------------- systems
            var bootstrap = Child(systems, "VelocityBootstrap").gameObject.AddComponent<VelocityBootstrap>();
            var bindings = Child(systems, "VelocitySceneBindings").gameObject.AddComponent<VelocitySceneBindings>();
            var flow = Child(systems, "VelocityGameFlow").gameObject.AddComponent<VelocityGameFlowController>();
            var levelManager = Child(systems, "VelocityLevelManager").gameObject.AddComponent<VelocityLevelManager>();
            var variantManager = Child(systems, "VelocityAdaptiveVariantManager").gameObject.AddComponent<VelocityAdaptiveVariantManager>();
            var router = Child(systems, "VelocityInputRouter").gameObject.AddComponent<VelocityInputRouter>();
            var replayGo = Child(systems, "VelocityReplaySystem").gameObject;
            var recorder = replayGo.AddComponent<VelocityReplayRecorder>();
            var ghost = replayGo.AddComponent<VelocityGhostReplayController>();
            var quizHost = Child(systems, "VelocityQuizSystem").gameObject;
            var audioGo = Child(systems, "VelocityAudio").gameObject;
            var audioSource = audioGo.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            var audio = audioGo.AddComponent<VelocityAudioHooks>();
            VelocityWiring.Set(audio, "source", audioSource);

            // ---------------- trains
            var trainA = ((GameObject)PrefabUtility.InstantiatePrefab(trains.prefabA, trainsRoot)).GetComponent<VelocityTrainController>();
            var trainB = ((GameObject)PrefabUtility.InstantiatePrefab(trains.prefabB, trainsRoot)).GetComponent<VelocityTrainController>();
            trainA.name = "TrainA_Blue";
            trainB.name = "TrainB_Red";
            trainA.transform.position = new Vector3(-8f, 0.08f, VelocityLayout.L1FarZ);
            trainB.transform.position = new Vector3(-16f, 0.08f, VelocityLayout.L1NearZ);
            trainA.transform.rotation = trainB.transform.rotation = Quaternion.LookRotation(Vector3.right);
            var registry = trainsRoot.gameObject.AddComponent<VelocityTrainRegistry>();
            registry.Configure(trainA, trainB);
            var telemetry = trainsRoot.gameObject.AddComponent<VelocityTrainTelemetry>();
            VelocityWiring.Set(telemetry, "registry", registry);
            foreach (var t in new[] { trainA, trainB })
            {
                VelocityWiring.Set(t.GetComponent<VelocityTrainSelectionInteractor>(), "flow", flow);
                VelocityWiring.Set(t, "tuning", data.tuning);
            }

            // ---------------- player rig (keeps the scene's original Main Camera and single AudioListener)
            var rig = VelocityPlayerRigBuilder.Build(player, camera, palette, actions);
            Vector3 eye = VelocityLayout.Eye;

            // ---------------- UI
            var uiRefs = new VelocityUISceneBuilder.Refs();
            VelocityUISceneBuilder.TitleBoard(ui, Child(shared, "Signs"), palette, eye);
            // The CONTROLS board was removed at the user's request; the HUD simply has no hint text.
            TMPro.TMP_Text controlsHint = null;
            uiRefs.board = VelocityUISceneBuilder.LevelsBoard(ui, palette, eye, data.levels);
            VelocityUISceneBuilder.Console(ui, Child(shared, "OperatorPlatform"), palette, eye, registry, flow, router, controlsHint, uiRefs);
            var labels = Child(ui, "TrainWorldLabels");
            uiRefs.cardA = VelocityUISceneBuilder.VelocityCard(labels, palette, trainA, rig.head.transform, VelocityAssetFactory.Hex(0x4D86FF));
            uiRefs.cardB = VelocityUISceneBuilder.VelocityCard(labels, palette, trainB, rig.head.transform, VelocityAssetFactory.Hex(0xFF6A3D));
            uiRefs.brakingA = VelocityUISceneBuilder.Braking(labels, palette, trainA, data.tuning, rig.head.transform);
            uiRefs.brakingB = VelocityUISceneBuilder.Braking(labels, palette, trainB, data.tuning, rig.head.transform);
            VelocityUISceneBuilder.Popups(ui, palette, eye, flow, data.questions, quizHost, uiRefs);

            // ---------------- environment and levels
            BuildEnvironment(shared, palette, station, light);
            var ctx = new VelocityLevelSceneBuilder.Context
            {
                palette = palette, trackPrefab = trackPrefab, turnoutPrefab = turnoutPrefab, trackPieceLength = trackBounds.size.z,
                railTop = trackBounds.max.y, eye = eye, brakingA = uiRefs.brakingA, brakingB = uiRefs.brakingB
            };
            var l1 = VelocityLevelSceneBuilder.Level1(ctx, levelsRoot, data.levels[0]);
            var l2 = VelocityLevelSceneBuilder.Level2(ctx, levelsRoot, data.levels[1], out var l2refs);
            var l3 = VelocityLevelSceneBuilder.Level3(ctx, levelsRoot, data.levels[2]);
            Note("Rail top height (m): " + trackBounds.max.y.ToString("F3") + "  track piece length (m): " + trackBounds.size.z.ToString("F2"));

            WireRest(root.transform, systems, interactions, camerasRoot, ui, palette, eye, data, monitorMat, rt, rig, uiRefs, l2refs,
                bootstrap, bindings, flow, levelManager, variantManager, router, recorder, ghost, audio, registry, telemetry, trainA, trainB, new[] { l1, l2, l3 }, trains);

            // Real size: the world was laid out in plan units (1 m = 0.25); scale it up and let rails measure metres.
            shared.localScale = Vector3.one * VelocityLayout.WorldScale;
            levelsRoot.localScale = Vector3.one * VelocityLayout.WorldScale;
            ui.Find("TitleBoard").localScale = Vector3.one * VelocityLayout.WorldScale;
            foreach (var rail in levelsRoot.GetComponentsInChildren<VelocityRailPath>(true))
                rail.Configure(rail.RailId, rail.MinimumDistance, rail.MaximumDistance, VelocityLayout.RailUnitsPerMetre);
            // The operator table, platform and all panels were laid out around a design eye facing +Z; move them as one
            // rigid set to the raised tower at the west end (viewpoint A).
            var turn = Quaternion.Euler(0f, VelocityLayout.StartYaw, 0f);
            Vector3 eyeWorld = VelocityLayout.StartPosition + Vector3.up * VelocityLayout.EyeHeight;
            Vector3 offset = eyeWorld - turn * VelocityLayout.DesignEye;
            foreach (var path in new[] { "UI/ThreeLevelsBoard", "UI/VelocityConsole", "UI/ActiveObjectivePanel", "UI/BriefingPanel",
                "UI/FailurePopup", "UI/LevelCompletePopup", "UI/FinalQuizPanel", "UI/PausePanel", "UI/ReplayOverlay", "UI/LevelQuestionPopup", "Cameras/CameraMonitor" })
            {
                var t = root.transform.Find(path);
                if (t == null) { Note("Station group missing: " + path); continue; }
                t.SetPositionAndRotation(offset, turn);
            }
            var start = VelocityLayout.StartPosition;
            rig.mover.SetBounds(new Vector2(start.x - 1.4f, start.x + 1.4f), new Vector2(start.z - 1.4f, start.z + 1.4f));
            EditorUtility.SetDirty(rig.mover);            // The table buttons replace the old desk levers; keep the lever objects (state + gate barriers) hidden.
            interactions.gameObject.SetActive(false);
            Note("Station bounds (m): " + VelocityModelNormalizer.RendererBounds(shared.Find("StationWrapper").gameObject).ToString());

            l1.gameObject.SetActive(false);
            l2.gameObject.SetActive(false);
            l3.gameObject.SetActive(false);

            ConfigureRendering(light);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AddToBuildSettings(VelocityLayout.ScenePath);
            AssetDatabase.SaveAssets();
            Note("Scene saved: " + VelocityLayout.ScenePath);
            System.IO.Directory.CreateDirectory("Logs/VelocityVR");
            System.IO.File.WriteAllLines("Logs/VelocityVR/build-log.txt", log);
        }

        static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        [MenuItem("Tools/Velocity VR/Add Velocity Scene To Build Settings")]
        public static void AddVelocitySceneToBuildSettings() { AddToBuildSettings(VelocityLayout.ScenePath); }

        public static void AddToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ------------------------------------------------------------------ environment

        static void BuildEnvironment(Transform shared, P.Palette p, GameObject stationPrefab, GameObject light)
        {
            var stationWrapper = Child(shared, "StationWrapper");
            if (stationPrefab != null)
            {
                var st = (GameObject)PrefabUtility.InstantiatePrefab(stationPrefab, stationWrapper);
                st.transform.localPosition = VelocityLayout.StationPosition;
                st.transform.localRotation = Quaternion.Euler(0f, VelocityLayout.StationYawDegrees, 0f);
                st.transform.localScale = Vector3.one * VelocityLayout.StationUniformScale;
                GameObjectUtility.SetStaticEditorFlags(st, StaticEditorFlags.BatchingStatic);
            }
            var mountains = Child(shared, "Mountains");
            P.Mountains(mountains, p);
            var trees = Child(shared, "Trees");
            int count = 0;
            count += P.Forest(trees, p, 101, new Rect(-95f, 13f, 190f, 50f), 70, P.BlockedForScenery);
            count += P.Forest(trees, p, 102, new Rect(-95f, -45f, 60f, 60f), 34, P.BlockedForScenery);
            count += P.Forest(trees, p, 103, new Rect(35f, -45f, 60f, 60f), 34, P.BlockedForScenery);
            count += P.Forest(trees, p, 104, new Rect(-95f, 64f, 190f, 40f), 50, P.BlockedForScenery);
            Note("Trees placed: " + count);
            P.Rocks(Child(shared, "Rocks"), p, 201, new Rect(-80f, -30f, 160f, 90f), 30, P.BlockedForScenery);
            var water = Child(shared, "Water");
            P.Place("BackRiver", water, P.Cube, p.water, new Vector3(0f, 0.04f, 57f), Quaternion.identity, new Vector3(320f, 0.03f, 8f), true, false);
            P.Place("BackRiverBed", water, P.Cube, p.riverBed, new Vector3(0f, 0.015f, 57f), Quaternion.identity, new Vector3(320f, 0.02f, 9.4f), true, false);
            var viaducts = Child(shared, "Viaduct");
            P.Viaduct(viaducts, p, new Vector3(-46f, 0f, 50f), new Vector3(-10f, 0f, 50f), 6.5f, 5, "StoneViaduct");
            P.Viaduct(viaducts, p, new Vector3(16f, 0f, 49f), new Vector3(44f, 0f, 49f), 5.5f, 4, "StoneViaductEast");
            var tunnels = Child(shared, "Tunnels");
            P.TunnelPortal(tunnels, p, new Vector3(86f, 0f, 1.5f), 90f, "TunnelMouthEast");
            var lamps = Child(shared, "Lamps");
            float[] lx = { -21f, -13f, 13f, 21f };
            for (int i = 0; i < lx.Length; i++) P.LampPost(lamps, p, new Vector3(lx[i], 0f, -3.6f), "Lamp_" + i);
            P.Clouds(Child(shared, "Clouds"), p);
            P.Ground(Child(shared, "Ground"), p);
            var lighting = Child(shared, "Lighting");
            if (light == null) { light = new GameObject("Directional Light"); light.AddComponent<Light>().type = LightType.Directional; }
            light.transform.SetParent(lighting, false);
            light.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            var l = light.GetComponent<Light>();
            l.type = LightType.Directional;
            l.color = new Color(1f, 0.95f, 0.86f);
            l.intensity = 1.35f;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.7f;
        }

        static void BuildPlatform(Transform t, P.Palette p)
        {
            P.Box("Deck", t, p.wood, new Vector3(0f, 3.9f, -15.4f), new Vector3(4.4f, 0.2f, 3.4f));
            foreach (var x in new[] { -2f, 2f })
                foreach (var z in new[] { -16.9f, -13.9f })
                    P.Place("Leg", t, P.Cylinder, p.woodDark, new Vector3(x, 1.9f, z), Quaternion.identity, new Vector3(0.25f, 1.95f, 0.25f));
            foreach (var x in new[] { -2.15f, 2.15f })
            {
                P.Box("RailSide", t, p.woodDark, new Vector3(x, 4.95f, -15.4f), new Vector3(0.06f, 0.06f, 3.3f));
                for (int i = 0; i < 4; i++) P.Box("RailPost", t, p.woodDark, new Vector3(x, 4.48f, -16.95f + i * 1.0f), new Vector3(0.06f, 0.95f, 0.06f));
            }
            P.Box("RailBack", t, p.woodDark, new Vector3(0f, 4.95f, -17.05f), new Vector3(4.3f, 0.06f, 0.06f));
            for (int i = 0; i < 10; i++) P.Box("Step_" + i, t, p.wood, new Vector3(-1.5f, 3.6f - i * 0.38f, -17.4f - i * 0.38f), new Vector3(1f, 0.08f, 0.4f));
        }

        static void ConfigureRendering(GameObject light)
        {
            RenderSettings.skybox = VelocityAssetFactory.Sky();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.62f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.31f, 0.25f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.84f, 0.95f);
            RenderSettings.fogStartDistance = 360f;
            RenderSettings.fogEndDistance = 1320f;
            if (light != null) RenderSettings.sun = light.GetComponent<Light>();
        }

        // ------------------------------------------------------------------ wiring

        static void WireRest(Transform root, Transform systems, Transform interactions, Transform camerasRoot, Transform ui, P.Palette p, Vector3 eye,
            VelocityLevelDataFactory.Bundle data, Material monitorMat, RenderTexture rt, VelocityPlayerRigBuilder.Rig rig, VelocityUISceneBuilder.Refs uiRefs,
            VelocityLevelSceneBuilder.Level2Refs l2, VelocityBootstrap bootstrap, VelocitySceneBindings bindings, VelocityGameFlowController flow,
            VelocityLevelManager levelManager, VelocityAdaptiveVariantManager variantManager, VelocityInputRouter router, VelocityReplayRecorder recorder,
            VelocityGhostReplayController ghost, VelocityAudioHooks audio, VelocityTrainRegistry registry, VelocityTrainTelemetry telemetry,
            VelocityTrainController trainA, VelocityTrainController trainB, VelocityLevelRoot[] levels, VelocityTrainFactory.Trains trains)
        {
            // interactions on the console's front edge
            Quaternion deskRot = Quaternion.identity;
            float y = 4.8725f, z = -14.64f;
            var dirA = VelocityUIFactory.Lever<VelocityDirectionLever>(interactions, "DirectionLeverA", new Vector3(-0.8f, y, z), deskRot, VelocityAssetFactory.Hex(0x2E7DF0), "A FORWARD", 1f, 30f, -30f, p);
            var gateA = VelocityUIFactory.Lever<VelocityStationGate>(interactions, "StationGateA", new Vector3(-0.53f, y, z), deskRot, VelocityAssetFactory.Hex(0xF08A1C), "GATE A\n(auto)", 1f, 25f, -35f, p);
            var start = VelocityUIFactory.Lever<VelocityStartSignalLever>(interactions, "StartSignalLever", new Vector3(-0.2f, y, z), deskRot, VelocityAssetFactory.Hex(0x37B34A), "START\n(or A)", 1f, 25f, -35f, p);
            var crossing = VelocityUIFactory.Lever<VelocityCrossingSignalLever>(interactions, "CrossingSignalLever", new Vector3(0.14f, y, z), deskRot, VelocityAssetFactory.Hex(0xFFC81E), "CROSSING", 1f, 30f, -30f, p);
            var brake = VelocityUIFactory.Lever<VelocityEmergencyBrakeLever>(interactions, "EmergencyBrakeLever", new Vector3(0.14f, y, z), deskRot, VelocityAssetFactory.Hex(0xE0261B), "EMERGENCY\nBRAKE", 1.25f, 25f, -40f, p);
            var gateB = VelocityUIFactory.Lever<VelocityStationGate>(interactions, "StationGateB", new Vector3(0.48f, y, z), deskRot, VelocityAssetFactory.Hex(0xF08A1C), "GATE B\n(auto)", 1f, 25f, -35f, p);
            var dirB = VelocityUIFactory.Lever<VelocityDirectionLever>(interactions, "DirectionLeverB", new Vector3(0.8f, y, z), deskRot, VelocityAssetFactory.Hex(0xE8502E), "B FORWARD", 1f, 30f, -30f, p);
            dirA.Configure(VelocityTrainId.A, registry, flow);
            dirB.Configure(VelocityTrainId.B, registry, flow);
            gateA.Configure(VelocityTrainId.A, l2.barrierA, flow);
            gateB.Configure(VelocityTrainId.B, l2.barrierB, flow);
            crossing.Configure(l2.crossing, flow);
            start.BindFlow(flow);
            brake.BindFlow(flow);
            foreach (var lever in new VelocityLeverBase[] { dirA, dirB, gateA, gateB, crossing, start, brake })
            {
                EditorUtility.SetDirty(lever);
                VelocityUIFactory.SetLayer(lever.gameObject, VelocityUIFactory.UILayer);
            }

            // cameras and monitor
            var overview = CameraNode(camerasRoot, "OverviewCamera", new Vector3(0f, 120f, -150f), Quaternion.LookRotation(new Vector3(0f, 0f, 30f) - new Vector3(0f, 120f, -150f)), 52f, rt);
            var follow = CameraNode(camerasRoot, "SelectedTrainFollowCamera", new Vector3(-14f, 3f, 1f), Quaternion.LookRotation(Vector3.right), 58f, rt);
            var followRig = follow.gameObject.AddComponent<VelocityTrainFollowCameraRig>();
            VelocityWiring.Set(followRig, "registry", registry);
            VelocityWiring.Set(followRig, "cameraTransform", follow.transform);
            VelocityUISceneBuilder.Monitor(camerasRoot, p, eye, monitorMat, out var modeLabel, out var toggle);
            var feed = camerasRoot.gameObject.AddComponent<VelocityCameraFeedController>();
            VelocityWiring.Set(feed, "followCamera", follow);
            VelocityWiring.Set(feed, "overviewCamera", overview);
            VelocityWiring.Set(feed, "feedTexture", rt);
            VelocityWiring.Set(feed, "modeLabel", modeLabel);
            VelocityWiring.Set(feed, "toggleButton", toggle);
            VelocityWiring.Set(feed, "registry", registry);

            // replay ghosts (pooled: one per train, reused by every replay)
            var ghosts = Child(systems.Find("VelocityReplaySystem"), "Ghosts");
            var ghostA = ((GameObject)PrefabUtility.InstantiatePrefab(trains.ghostA, ghosts)).transform;
            var ghostB = ((GameObject)PrefabUtility.InstantiatePrefab(trains.ghostB, ghosts)).transform;
            var arrowA = P.Place("GhostArrowA", ghosts, P.ArrowMesh(), p.blue, Vector3.zero, Quaternion.identity, new Vector3(3f, 3f, 3f), false, false).transform;
            var arrowB = P.Place("GhostArrowB", ghosts, P.ArrowMesh(), p.red, Vector3.zero, Quaternion.identity, new Vector3(3f, 3f, 3f), false, false).transform;
            var marker = P.Place("CausalMarker", ghosts, P.Sphere, VelocityAssetFactory.Unlit("Velocity_CausalMarker", new Color(1f, 0.2f, 0.1f, 0.55f), true), Vector3.zero, Quaternion.identity, new Vector3(13f, 6f, 13f), false, false).transform;
            ghostA.gameObject.SetActive(false); ghostB.gameObject.SetActive(false); arrowA.gameObject.SetActive(false); arrowB.gameObject.SetActive(false); marker.gameObject.SetActive(false);
            VelocityWiring.Set(recorder, "tuning", data.tuning);
            VelocityWiring.Set(ghost, "tuning", data.tuning);
            VelocityWiring.Set(ghost, "ghostA", ghostA);
            VelocityWiring.Set(ghost, "ghostB", ghostB);
            VelocityWiring.Set(ghost, "arrowA", arrowA);
            VelocityWiring.Set(ghost, "arrowB", arrowB);
            VelocityWiring.Set(ghost, "causalMarker", marker);
            VelocityWiring.Set(ghost, "overlayRoot", uiRefs.replayOverlay.gameObject);
            VelocityWiring.Set(ghost, "titleText", uiRefs.replayTitle);
            VelocityWiring.Set(ghost, "infoText", uiRefs.replayInfo);
            VelocityWiring.Set(ghost, "separationText", uiRefs.replaySeparation);
            VelocityWiring.Set(ghost, "formulaText", uiRefs.replayFormula);
            VelocityWiring.Set(ghost, "skipButton", uiRefs.replaySkip);
            VelocityWiring.SetFloat(ghost, "arrowHeight", 6f);
            VelocityWiring.SetFloat(ghost, "arrowLengthMultiplier", 3f);

            // systems
            VelocityWiring.SetArray(levelManager, "levelRoots", levels);
            VelocityWiring.Set(levelManager, "registry", registry);
            VelocityWiring.Set(levelManager, "tuning", data.tuning);
            VelocityWiring.Set(levelManager, "telemetry", telemetry);
            VelocityWiring.SetArray(levelManager, "brakingVisualizers", new Object[] { uiRefs.brakingA, uiRefs.brakingB });
            VelocityWiring.SetArray(levelManager, "directionLevers", new Object[] { dirA, dirB });
            VelocityWiring.Set(levelManager, "startLever", start);
            VelocityWiring.Set(levelManager, "crossingLever", crossing);
            VelocityWiring.SetArray(levelManager, "gateControls", new Object[] { gateA, gateB });
            VelocityWiring.Set(levelManager, "emergencyLever", brake);
            VelocityWiring.Set(router, "xrInputBehaviour", rig.xrInput);
            VelocityWiring.Set(router, "desktopInputBehaviour", rig.desktop);
            VelocityWiring.Set(router, "flow", flow);
            VelocityWiring.Set(router, "registry", registry);
            VelocityWiring.Set(router, "tuning", data.tuning);
            VelocityWiring.Set(router, "cameraFeed", feed);
            VelocityWiring.Set(router, "mover", rig.mover);
            VelocityWiring.SetLayerMask(router, "pointerMask", ~(1 << 2));
            VelocityWiring.Set(flow, "bindings", bindings);
            VelocityWiring.Set(bootstrap, "bindings", bindings);
            VelocityWiring.Set(uiRefs.quiz, "flow", flow);

            bindings.flow = flow; bindings.levelManager = levelManager; bindings.variantManager = variantManager; bindings.inputRouter = router;
            bindings.replayRecorder = recorder; bindings.ghostReplay = ghost; bindings.quiz = uiRefs.quiz; bindings.audioHooks = audio; bindings.tuning = data.tuning;
            bindings.registry = registry; bindings.telemetry = telemetry; bindings.trainA = trainA; bindings.trainB = trainB;
            bindings.levelRoots = levels;
            bindings.xrOrigin = rig.origin; bindings.headCamera = rig.head; bindings.cameraFeed = feed; bindings.followRig = followRig;
            bindings.hud = uiRefs.hud; bindings.briefing = uiRefs.briefing; bindings.objectivePanel = uiRefs.objective; bindings.failurePopup = uiRefs.failure;
            bindings.completePopup = uiRefs.complete; bindings.levelBoard = uiRefs.board; bindings.pausePanel = uiRefs.pause; bindings.levelQuestion = uiRefs.question; var consoleT = root.transform.Find("UI/VelocityConsole"); var controls = new List<GameObject>(); if (consoleT == null) Note("VelocityConsole not found for bindings.tableControls"); else foreach (Transform child in consoleT) if (child.name != "OperatorTable") controls.Add(child.gameObject); var nextStepT = root.transform.Find("UI/ActiveObjectivePanel"); if (nextStepT != null) controls.Add(nextStepT.gameObject); bindings.tableControls = controls.ToArray(); Note("Table controls hidden under popups: " + string.Join(", ", controls.ConvertAll(c => c.name)));
            bindings.startLever = start; bindings.directionLeverA = dirA; bindings.directionLeverB = dirB; bindings.crossingLever = crossing;
            bindings.gateA = gateA; bindings.gateB = gateB; bindings.emergencyLever = brake;
            EditorUtility.SetDirty(bindings);
        }

        static Camera CameraNode(Transform parent, string name, Vector3 pos, Quaternion rot, float fov, RenderTexture rt)
        {
            var go = Child(parent, name).gameObject;
            go.transform.SetPositionAndRotation(pos, rot);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1600f;
            cam.targetTexture = rt;
            cam.cullingMask = ~(1 << VelocityUIFactory.UILayer);
            cam.depth = -5f;
            cam.enabled = false;
            cam.stereoTargetEye = StereoTargetEyeMask.None;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            return cam;
        }
    }
}