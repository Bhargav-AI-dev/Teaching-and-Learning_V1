using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using K = TeachingAndLearning.NonUniformMotionVR.EditorTools.NumUIKit;
using MK = TeachingAndLearning.NonUniformMotionVR.EditorTools.NumMeshKit;
using ML = TeachingAndLearning.NonUniformMotionVR.EditorTools.NumMaterialLibraryBuilder;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Idempotent builder of Assets/Scenes/Non_Unifrom_Motion.unity. Replaces only the generated root
    /// "NonUniformMotionVR_Root", re-uses the scene's Main Camera and Directional Light, uses Undo, keeps the scene GUID
    /// and saves only this scene.
    /// </summary>
    public static class NumSceneBuilder
    {
        public const string RootName = "NonUniformMotionVR_Root";

        [MenuItem("Tools/Teaching & Learning/Non-Uniform Motion/2 Build or Rebuild Scene", false, 2)]
        public static void MenuBuild()
        {
            bool ok = Build(out string report);
            Debug.Log("[Non-Uniform Motion] scene build\n" + report);
            EditorUtility.DisplayDialog("Non-Uniform Motion", ok ? "Scene built and saved." : "Scene build failed. See the Console.", "OK");
        }

        static Transform Child(Transform p, string name) { var t = new GameObject(name).transform; t.SetParent(p, false); return t; }

        public static bool Build(out string report)
        {
            var sb = new StringBuilder();
            if (AssetDatabase.AssetPathToGUID(NumEditorPaths.ScenePath) != NumEditorPaths.SceneGuid) sb.AppendLine("WARNING: scene GUID differs from the recorded one");
            var scene = EditorSceneManager.OpenScene(NumEditorPaths.ScenePath, OpenSceneMode.Single);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(NumEditorPaths.CartPrefab) == null || AssetDatabase.LoadAssetAtPath<GameObject>(NumEditorPaths.HillPrefab) == null)
            {
                bool ok = NumGlbImportMenu.ImportAll(out string imp);
                sb.AppendLine("GLB import (prefabs were missing):\n" + imp);
                if (!ok) { report = sb.ToString(); return false; }
                scene = EditorSceneManager.OpenScene(NumEditorPaths.ScenePath, OpenSceneMode.Single);
            }
            ML.ResetCache();
            MK.BeginSession();
            var pal = ML.Materials();

            // rescue camera + light from a previous build, then remove the old generated root
            Camera cam = null; Light sun = null;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) if (c.CompareTag("MainCamera") || c.name == "Main Camera") { cam = c; break; }
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) if (l.type == LightType.Directional) { sun = l; break; }
            if (cam != null) cam.transform.SetParent(null, true);
            if (sun != null) sun.transform.SetParent(null, true);
            foreach (var go in scene.GetRootGameObjects()) if (go.name == RootName) Undo.DestroyObjectImmediate(go);
            // remove duplicates of camera/light/listeners that are not the kept ones
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) if (c != cam) Undo.DestroyObjectImmediate(c.gameObject);

            var root = new GameObject(RootName).transform;
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Non-Uniform Motion");
            var systems = Child(root, "Systems");
            var player = Child(root, "Player");
            var coaster = Child(root, "Coaster");
            var levelRoots = Child(root, "LevelRoots");
            var env = Child(root, "Environment");
            var worldUI = Child(root, "WorldUI");
            var lighting = Child(root, "Lighting");

            // ---- path, recorder, config -------------------------------------------------------------
            var pathGo = Child(coaster, "TrackPath").gameObject;
            var path = pathGo.AddComponent<NumTrackPath>();
            path.knots = NumCourseDesign.Knots();
            path.bankDesignSpeed = 11f;
            path.maxBankDegrees = 22f;
            path.Rebuild();
            path.sections = NumCourseDesign.Sections(path);
            NumTrackPath MakePath(string pathName, List<NumTrackKnot> knots)
            {
                var p = Child(coaster, pathName).gameObject.AddComponent<NumTrackPath>();
                p.closed = false; p.knots = knots; p.bankDesignSpeed = 11f; p.maxBankDegrees = 22f; p.Rebuild();
                return p;
            }
            var pathL1 = MakePath("TrackPath_L1", NumCourseDesign.Level1Knots()); pathL1.sections = NumCourseDesign.Level1Sections(pathL1);
            var pathL3 = MakePath("TrackPath_L3", NumCourseDesign.Level3Knots()); pathL3.sections = NumCourseDesign.Level3Sections(pathL3);
            var recorder = Child(systems, "NUM_MotionRecorder").gameObject.AddComponent<NumMotionRecorder>();
            var config = NumConfigAssetBuilder.BuildAll(path, pathL1, pathL3, sb);

            // ---- environment and track ----------------------------------------------------------------
            var terrain = new NumTerrainFunction(path, pathL1, pathL3);
            NumEnvironmentBuilder.Build(env, path, terrain);
            var trackRoot = Child(env, "CoasterTrack");
            NumPackTrackBuilder.ResetCache();
            foreach (var (tp, tn) in new[] { (path, "Main"), (pathL1, "L1"), (pathL3, "L3") })
            {
                NumPackTrackBuilder.Build(tp, trackRoot, tn, 0f, tp.Length);
                NumTrackMeshBuilder.BuildSupports(tp, trackRoot, terrain, 0f, tp.Length, tn);
            }

            // ---- coaster -------------------------------------------------------------------------------
            var motion = Child(coaster, "MotionController").gameObject;
            var controller = motion.AddComponent<NumCoasterController>();
            var sensor = motion.AddComponent<NumTrackSectionSensor>();
            sensor.coaster = controller; sensor.path = path;
            var cart = NumRigBuilder.BuildCart(coaster, recorder, sensor);
            var trailing = new List<Transform>();
            for (int i = 1; i <= 2; i++) trailing.Add(NumRigBuilder.CartVisual(coaster, "TrailingCar" + i, false));
            controller.path = path; controller.physics = config.physics; controller.recorder = recorder; controller.cartRoot = cart.root;
            controller.trailingCars = trailing.ToArray(); controller.carSpacing = 3.25f;
            var display = Child(coaster, "ParkedDisplayTrain");
            for (int i = 0; i < 3; i++)
            {
                var car = NumRigBuilder.CartVisual(display, "DisplayCar" + i, false);
                var f = path.Evaluate(path.KnotDistance("liftEnd") - 2f - i * 3.25f);
                car.SetPositionAndRotation(f.position, Quaternion.LookRotation(f.tangent, f.up));
            }
            var ghostRoot = Child(coaster, "OneSecondMarkers");
            var template = new GameObject("GhostMarkerTemplate");
            template.transform.SetParent(ghostRoot, false);
            K.Place("Bar", template.transform, MK.Cube(), pal.ghost, new Vector3(0f, 0.12f, 0f), Quaternion.identity, new Vector3(1.6f, 0.06f, 0.14f));
            K.Place("Post", template.transform, MK.Cube(), pal.ghost, new Vector3(0.95f, 0.45f, 0f), Quaternion.identity, new Vector3(0.05f, 0.7f, 0.05f));
            K.Place("Bead", template.transform, MK.Sphere(), pal.ghost, new Vector3(0.95f, 0.85f, 0f), Quaternion.identity, Vector3.one * 0.18f);
            var markers = ghostRoot.gameObject.AddComponent<NumEqualTimeMarkerPool>();
            markers.coaster = controller; markers.path = path; markers.markerTemplate = template; markers.capacity = 80;
            template.SetActive(false);
            var gatesRoot = Child(coaster, "Gates");
            var gatePool = gatesRoot.gameObject.AddComponent<NumGatePresenter>();
            gatePool.recorder = recorder;
            var gateList = new List<Transform>(); var gateLabels = new List<TMPro.TMP_Text>();
            for (int i = 0; i < 80; i++)
            {
                var g = Child(gatesRoot, "Gate" + i);
                K.Place("PostL", g, MK.Cube(), pal.ghost, new Vector3(-0.95f, 1.0f, 0f), Quaternion.identity, new Vector3(0.07f, 2.1f, 0.07f));
                K.Place("PostR", g, MK.Cube(), pal.ghost, new Vector3(0.95f, 1.0f, 0f), Quaternion.identity, new Vector3(0.07f, 2.1f, 0.07f));
                K.Place("Top", g, MK.Cube(), pal.ghost, new Vector3(0f, 2.05f, 0f), Quaternion.identity, new Vector3(1.97f, 0.07f, 0.07f));
                var lr = K.Node("LabelRoot", g, new Vector3(0f, 2.75f, 0f)).transform;
                K.Badge(lr, "Back", new Vector3(0f, 0f, 0.02f), new Vector2(1.7f, 0.62f), pal.navy, 0.3f);
                var lab = K.Text(lr, "Label", "", new Vector3(0f, 0f, -0.03f), new Vector2(1.65f, 0.6f), 0.26f, K.Cyan, TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold, false, true);
                g.gameObject.SetActive(false);
                gateList.Add(g); gateLabels.Add(lab);
            }
            gatePool.gates = gateList.ToArray(); gatePool.labels = gateLabels.ToArray();

            // ---- rig -----------------------------------------------------------------------------------
            var rig = NumRigBuilder.BuildRig(player, cam != null ? cam.gameObject : null);
            var follower = rig.origin.gameObject.AddComponent<NumRideRigFollower>();
            follower.seatAnchor = cart.seat; follower.rig = rig.origin; follower.horizonStabilization = config.defaultHorizonStabilization;

            // ---- systems ---------------------------------------------------------------------------------
            var router = Child(systems, "NUM_InputRouter").gameObject.AddComponent<NumInputRouter>();
            router.desktop = rig.desktop; router.xr = rig.xr; router.pointerMask = 1 << K.UILayer;
            var selector = Child(systems, "NUM_VariantSelector").gameObject.AddComponent<NumVariantSelector>();
            var feedbackGo = Child(systems, "NUM_RideFeedback").gameObject;
            var audioSrc = feedbackGo.AddComponent<AudioSource>();
            audioSrc.playOnAwake = true; audioSrc.loop = true; audioSrc.spatialBlend = 0f;
            var rideAudio = feedbackGo.AddComponent<NumProceduralRideAudio>();
            rideAudio.coaster = controller; rideAudio.volume = config.defaultAudioVolume;
            var rideFeedback = feedbackGo.AddComponent<NumRideFeedback>();
            rideFeedback.coaster = controller; rideFeedback.router = router; rideFeedback.rideAudio = rideAudio; rideFeedback.markers = markers;
            var comfort = feedbackGo.AddComponent<NumComfortController>();
            comfort.coaster = controller; comfort.follower = follower; comfort.xr = rig.xr; comfort.rideAudio = rideAudio;
            comfort.vignette = rig.vignette; comfort.fade = rig.fade; comfort.vignetteLevel = config.defaultVignette;
            comfort.horizonStabilization = config.defaultHorizonStabilization; comfort.audioVolume = config.defaultAudioVolume; comfort.hapticIntensity = config.defaultHapticIntensity;
            var recenter = feedbackGo.AddComponent<NumRecenterController>();
            recenter.rig = rig.origin; recenter.cameraOffset = rig.cameraOffset; recenter.head = rig.head.transform; recenter.desktop = rig.desktop;
            var flowGo = Child(systems, "NUM_GameFlow").gameObject;
            var flow = flowGo.AddComponent<NumGameFlowController>();
            var sceneRouter = flowGo.AddComponent<NumSceneRouter>();
            sceneRouter.nextTopicSceneName = config.nextTopicSceneName;
            var boot = Child(systems, "NUM_AppBootstrap").gameObject.AddComponent<NumAppBootstrap>();
            boot.transform.SetAsFirstSibling();

            // ---- UI -------------------------------------------------------------------------------------
            var ui = NumUIBuilder.Build(worldUI, recorder, rig.origin);
            ui.labels.path = path; ui.labels.coaster = controller; ui.labels.physics = config.physics; ui.labels.viewer = rig.head.transform;
            rig.desktop.desktopHands = null;
            cart.dashboard.router = router;
            for (int i = 0; i < 2; i++)
            {
                var h = (i == 0 ? cart.leftHandle : cart.rightHandle).gameObject.AddComponent<NumRideHandle>();
                h.left = i == 0; h.router = router; h.gloveOnHandle = cart.gloves[i]; h.controllerHand = i == 0 ? rig.leftHandVisual : rig.rightHandVisual;
            }

            // ---- levels ----------------------------------------------------------------------------------
            var l1 = Child(levelRoots, "Level1_Uphill");
            var l2 = Child(levelRoots, "Level2_Downhill");
            var l3 = Child(levelRoots, "Level3_ComplexRide");
            float D(string k) => path.KnotDistance(k);
            float D1(string k) => pathL1.KnotDistance(k);
            float D3(string k) => pathL3.KnotDistance(k);
            var a2 = config.Level(2).variants[0];
            NumTrackMeshBuilder.ZoneArrow(pathL1, l1, "L1_Rise", D1("l1_rise0"), D1("l1_top") - 1f, pal.zoneBlue);
            NumTrackMeshBuilder.ZoneArrow(pathL1, l1, "L1_Drop", D1("l1_top") + 1f, D1("l1_bottom") - 1f, pal.zoneOrange);
            NumTrackMeshBuilder.ZoneArrow(pathL1, l1, "L1_Climb", D1("l1_bottom") + 1f, pathL1.Length - 3f, pal.zonePurple);
            NumTrackMeshBuilder.ZoneArrow(path, l2, "L2_Climb", a2.liftEndDistance + 1f, D("crestA") - 1f, pal.zoneBlue);
            NumTrackMeshBuilder.ZoneArrow(path, l2, "L2_Crest", D("crestA"), D("dsA") - 2f, pal.zoneCyan);
            NumTrackMeshBuilder.ZoneArrow(path, l2, "L2_Drop", D("dsA") + 1f, D("brake0") - 1f, pal.zoneOrange);
            NumTrackMeshBuilder.ZoneArrow(path, l2, "L2_Brake", D("brake0"), D("brake1"), pal.zoneBrake, 0.6f, 0.9f);
            NumTrackMeshBuilder.ZoneArrow(path, l2, "L2_Curve", D("cv0"), D("cv3"), pal.zoneGreen);
            NumTrackMeshBuilder.ZoneArrow(path, l2, "L2_Hill", D("dip"), D("hill2"), pal.zonePurple);
            NumTrackMeshBuilder.ZoneArrow(pathL3, l3, "L3_Top", D3("l3_launchEnd") + 2f, D3("l3_top") - 1f, pal.zoneBlue);
            NumTrackMeshBuilder.ZoneArrow(pathL3, l3, "L3_Plunge", D3("l3_top") + 1f, D3("l3_bottom") - 1f, pal.zoneOrange);
            NumTrackMeshBuilder.ZoneArrow(pathL3, l3, "L3_Steady", D3("l3_steady0"), D3("l3_steady1"), pal.zoneGreen);
            BrakeSign(path, l2, D("brake0"), pal);
            var c1 = l1.gameObject.AddComponent<NumUphillLevelController>();
            var c2 = l2.gameObject.AddComponent<NumDownhillLevelController>();
            var c3 = l3.gameObject.AddComponent<NumComplexRideLevelController>();
            int n = 1;
            foreach (NumLevelController lc in new NumLevelController[] { c1, c2, c3 })
            {
                lc.definition = config.Level(n); lc.path = n == 1 ? pathL1 : n == 3 ? pathL3 : path; lc.physics = config.physics; lc.levelRoot = lc.gameObject; n++;
            }
            l1.gameObject.SetActive(false); l2.gameObject.SetActive(true); l3.gameObject.SetActive(false);

            // ---- wiring ----------------------------------------------------------------------------------
            flow.config = config; flow.router = router; flow.coaster = controller; flow.recorder = recorder; flow.path = path; flow.selector = selector;
            flow.sceneRouter = sceneRouter; flow.comfort = comfort; flow.recenter = recenter; flow.markers = markers; flow.rideFeedback = rideFeedback;
            flow.sensor = sensor; flow.rideAudio = rideAudio; flow.levels = new NumLevelController[] { c1, c2, c3 };
            flow.instruction = ui.instruction; flow.console = ui.console; flow.popup = ui.popup; flow.quiz = ui.quiz; flow.toast = ui.toast;
            flow.credits = ui.credits; flow.pause = ui.pause; flow.labels = ui.labels; flow.worldGraph = ui.worldGraph; flow.evidenceGraph = ui.evidenceGraph;
            flow.evidenceGraphPanel = ui.evidencePanel; flow.gates = gatePool; gatePool.viewer = rig.head.transform; flow.completionPanel = ui.completionPanel; flow.hideDuringRide = new[] { display.gameObject };
            ui.pause.comfort = comfort;
            boot.config = config; boot.flow = flow; boot.router = router; boot.coaster = controller; boot.path = path;

            // ---- lighting & atmosphere ------------------------------------------------------------------------
            if (sun == null) { sun = new GameObject("Directional Light").AddComponent<Light>(); sun.type = LightType.Directional; }
            sun.transform.SetParent(lighting, true);
            sun.name = "Directional Light";
            sun.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            RenderSettings.skybox = ML.Sky();
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.66f, 0.66f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.4f, 0.32f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.72f, 0.84f, 0.97f);
            RenderSettings.fogStartDistance = 140f;
            RenderSettings.fogEndDistance = 520f;

            // ---- initial pose: Level 3 design view at the station --------------------------------------------
            controller.PlaceAt(0f);
            follower.Snap();
            rig.lookPivot.localRotation = Quaternion.Euler(NumCourseDesign.DesignPitch, 0f, 0f);
            ui.cockpitPanels.GetComponent<NumFollowAnchor>().Snap();
            foreach (var p in new GameObject[] { ui.console.panel, ui.popup.panel, ui.quiz.panel, ui.credits.panel, ui.pause.panel, ui.evidencePanel, ui.completionPanel, ui.instruction.introPanel, ui.toast.root, ui.instruction.objectiveBoard })
                if (p != null) p.SetActive(false);
            cart.arrowRoot.gameObject.SetActive(false);
            var defs = config.Level(2).variants[0].checkpoints;
            ui.labels.Configure(defs);

            MK.EndSession();
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, NumEditorPaths.ScenePath);
            AssetDatabase.SaveAssets();
            sb.AppendLine(saved ? "scene saved: " + NumEditorPaths.ScenePath : "ERROR: scene save failed");
            report = sb.ToString();
            return saved;
        }

        static void BrakeSign(NumTrackPath path, Transform parent, float distance, ML.Palette pal)
        {
            var f = path.Evaluate(distance);
            var sign = K.Node("BrakeZoneSign", parent, Vector3.zero).transform;
            sign.position = f.position + f.right * 2.2f + Vector3.up * 2.6f;
            sign.rotation = Quaternion.LookRotation(-f.tangent, Vector3.up);
            K.Place("Post", sign, MK.Cube(), pal.support, new Vector3(0f, -1.6f, 0.05f), Quaternion.identity, new Vector3(0.12f, 3.2f, 0.12f));
            K.Badge(sign, "Plate", Vector3.zero, new Vector2(2.2f, 0.9f), pal.zoneBrake);
            K.Text(sign, "Text", "BRAKE ZONE", new Vector3(0f, 0f, -0.04f), new Vector2(2.1f, 0.8f), 0.36f, Color.white, TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold, true, false);
        }
    }
}