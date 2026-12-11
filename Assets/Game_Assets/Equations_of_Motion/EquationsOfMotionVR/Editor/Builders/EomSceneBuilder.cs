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

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>
    /// Assembles Assets/Scenes/Equations_of_Motion.unity. Idempotent: the existing Main Camera and Directional Light are
    /// reused, the previous EquationsOfMotionVR_Root is replaced, and only this scene is saved (GUID preserved).
    /// </summary>
    public static class EomSceneBuilder
    {
        public const string RootName = "EquationsOfMotionVR_Root";
        public const float EyeHeight = 1.6f;
        public static readonly Vector3[] StandPositions = { new Vector3(0f, 0f, -0.05f), new Vector3(0f, 0f, 11.8f), new Vector3(0f, 0f, 18.8f) };
        public static readonly Vector3[] PopupPositions = { new Vector3(0f, 1.52f, 0.7f), new Vector3(0f, 1.62f, 12.95f), new Vector3(0f, 1.55f, 20.5f) };
        public static readonly float[] PopupScales = { 0.62f, 0.85f, 1f };
        public static readonly float[] StandPitch = { 12f, -12f, -3f };

        static InputActionProperty Action(string name, string binding, string control)
        {
            return new InputActionProperty(new InputAction(name, InputActionType.Value, binding, expectedControlType: control));
        }

        static void Tracked(GameObject go, string device)
        {
            var tpd = go.GetComponent<TrackedPoseDriver>(); if (tpd == null) tpd = go.AddComponent<TrackedPoseDriver>();
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            bool hmd = device == "HMD";
            tpd.positionInput = Action(go.name + " Position", hmd ? "<XRHMD>/centerEyePosition" : "<XRController>{" + device + "}/devicePosition", "Vector3");
            tpd.rotationInput = Action(go.name + " Rotation", hmd ? "<XRHMD>/centerEyeRotation" : "<XRController>{" + device + "}/deviceRotation", "Quaternion");
            tpd.trackingStateInput = Action(go.name + " Tracking State", hmd ? "<XRHMD>/trackingState" : "<XRController>{" + device + "}/trackingState", "Integer");
        }

        static T Add<T>(GameObject go) where T : Component { var c = go.GetComponent<T>(); return c != null ? c : go.AddComponent<T>(); }

        public sealed class Info { public int Objects; public string ScenePath; public string Guid; }

        public static Info Build(EomGameConfig config)
        {
            var scene = EditorSceneManager.OpenScene(EomEditorPaths.ScenePath, OpenSceneMode.Single);
            EomEditorKit.ResetCache();
            config = AssetDatabase.LoadAssetAtPath<EomGameConfig>(EomContentDataBuilder.ConfigPath) ?? config;

            // keep the existing camera and light; remove only our previous root / extras
            var cam = Object.FindAnyObjectByType<Camera>(FindObjectsInactive.Include);
            Light sun = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) if (l.type == LightType.Directional) { sun = l; break; }
            var camGo = cam != null ? cam.gameObject : new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            var sunGo = sun != null ? sun.gameObject : new GameObject("Directional Light", typeof(Light));
            camGo.transform.SetParent(null, true);
            sunGo.transform.SetParent(null, true);
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go == camGo || go == sunGo) continue;
                if (go.name == RootName || go.name == "EventSystem") Undo.DestroyObjectImmediate(go);
            }
            foreach (var extra in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) if (extra.gameObject != camGo) Undo.DestroyObjectImmediate(extra.gameObject);
            foreach (var extra in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include)) if (extra.gameObject != camGo) Object.DestroyImmediate(extra);
            foreach (Transform ch in new List<Transform>(camGo.GetComponentsInChildren<Transform>(true))) if (ch != camGo.transform && ch != null) Object.DestroyImmediate(ch.gameObject);
            foreach (var f in camGo.GetComponents<EomScreenFader>()) Object.DestroyImmediate(f);

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build Equations of Motion");
            var R = root.transform;
            var systems = EomEditorKit.Node("Systems", R, Vector3.zero).transform;
            var player = EomEditorKit.Node("Player", R, Vector3.zero).transform;
            var env = EomEditorKit.Node("Environment", R, Vector3.zero).transform;
            var stationsRoot = EomEditorKit.Node("Stations", R, Vector3.zero).transform;
            var worldUi = EomEditorKit.Node("WorldUI", R, Vector3.zero).transform;

            // ------------------------------------------------ environment and lighting
            EomEnvironmentBuilder.Build(env);
            var lighting = EomEditorKit.Node("Lighting", env, Vector3.zero).transform;
            sunGo.name = "Directional Light";
            sunGo.transform.SetParent(lighting, true);
            EomEnvironmentBuilder.Lighting(sunGo.GetComponent<Light>());

            // ------------------------------------------------ stations and UI
            var l1 = EomStationBuilder.Level1(stationsRoot, worldUi);
            var l2 = EomStationBuilder.Level2(stationsRoot);
            var l3 = EomGalleryBuilder.Level3(stationsRoot);
            var ui = EomWorldUiBuilder.Build(worldUi, config);
            var exit = EomGalleryBuilder.FinalExit(R);
            var anchorsRoot = EomEditorKit.Node("StationAnchors", stationsRoot, Vector3.zero).transform;
            var stands = new Transform[3];
            var popups = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                stands[i] = EomEditorKit.Node("Stand_L" + (i + 1), anchorsRoot, StandPositions[i], Quaternion.Euler(StandPitch[i], 0f, 0f)).transform;
                popups[i] = EomEditorKit.Node("Popup_L" + (i + 1), anchorsRoot, PopupPositions[i]).transform;
                popups[i].localScale = Vector3.one * PopupScales[i];
            }

            // ------------------------------------------------ player rig
            var origin = EomEditorKit.Node("XR Origin", player, StandPositions[0]);
            var offset = EomEditorKit.Node("Camera Offset", origin.transform, Vector3.zero);
            var lookPivot = EomEditorKit.Node("Look Pivot (desktop)", offset.transform, new Vector3(0f, EyeHeight, 0f), Quaternion.Euler(8f, 0f, 0f));
            camGo.name = "Main Camera"; camGo.tag = "MainCamera";
            camGo.transform.SetParent(lookPivot.transform, false);
            camGo.transform.localPosition = Vector3.zero; camGo.transform.localRotation = Quaternion.identity;
            var camera = camGo.GetComponent<Camera>();
            Add<AudioListener>(camGo);
            camera.nearClipPlane = 0.03f; camera.farClipPlane = 2500f; camera.fieldOfView = 80f; camera.clearFlags = CameraClearFlags.Skybox;
            var camData = camera.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = false; camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            Tracked(camGo, "HMD");
            var xr = Add<XROrigin>(origin);
            xr.Camera = camera; xr.CameraFloorOffsetObject = offset;
            xr.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            xr.CameraYOffset = 0f;
            var left = EomEditorKit.Node("Left Controller", offset.transform, new Vector3(-0.25f, 1.1f, 0.35f));
            var right = EomEditorKit.Node("Right Controller", offset.transform, new Vector3(0.25f, 1.1f, 0.35f));
            Tracked(left, "LeftHand"); Tracked(right, "RightHand");
            var gloveL = EomEditorKit.Place("Glove", left.transform, EomEditorKit.SaveMesh(EomMeshFactory.Glove("EomGloveLeft", true)), EomEditorKit.M("glove"), new Vector3(0f, -0.02f, -0.04f)).gameObject;
            var gloveR = EomEditorKit.Place("Glove", right.transform, EomEditorKit.SaveMesh(EomMeshFactory.Glove("EomGloveRight", false)), EomEditorKit.M("glove"), new Vector3(0f, -0.02f, -0.04f)).gameObject;
            var mountL = EomEditorKit.Node("BlasterMount", left.transform, new Vector3(0f, -0.01f, 0.02f)).transform;
            var mountR = EomEditorKit.Node("BlasterMount", right.transform, new Vector3(0f, -0.01f, 0.02f)).transform;
            var rays = new LineRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                var rg = EomEditorKit.Node(i == 0 ? "LeftRay" : "RightRay", origin.transform, Vector3.zero);
                var lr = rg.AddComponent<LineRenderer>();
                lr.positionCount = 2; lr.useWorldSpace = true; lr.widthMultiplier = 0.005f; lr.sharedMaterial = EomEditorKit.M("ray");
                lr.shadowCastingMode = ShadowCastingMode.Off; lr.enabled = false;
                rays[i] = lr;
            }
            var desktopFallback = EomEditorKit.Node("DesktopFallback", player, Vector3.zero);
            var desktopHands = EomEditorKit.Node("DesktopHands", camGo.transform, Vector3.zero);
            EomEditorKit.Place("GloveLeft", desktopHands.transform, EomEditorKit.SaveMesh(EomMeshFactory.Glove("EomGloveLeft", true)), EomEditorKit.M("glove"), new Vector3(-0.3f, -0.36f, 0.52f), Quaternion.Euler(30f, 18f, 0f), Vector3.one * 0.8f).shadowCastingMode = ShadowCastingMode.Off;
            EomEditorKit.Place("GloveRight", desktopHands.transform, EomEditorKit.SaveMesh(EomMeshFactory.Glove("EomGloveRight", false)), EomEditorKit.M("glove"), new Vector3(0.3f, -0.36f, 0.52f), Quaternion.Euler(30f, -18f, 0f), Vector3.one * 0.8f).shadowCastingMode = ShadowCastingMode.Off;
            var desktopMount = EomEditorKit.Node("DesktopBlasterMount", camGo.transform, new Vector3(0.2f, -0.2f, 0.42f)).transform;
            var fadeQuad = EomEditorKit.Place("FadeQuad", camGo.transform, EomEditorKit.SaveMesh(EomMeshFactory.Quad("EomFadeQuad", 2f, 2f)), EomEditorKit.M("fade"), new Vector3(0f, 0f, 0.1f));
            fadeQuad.shadowCastingMode = ShadowCastingMode.Off; fadeQuad.receiveShadows = false; fadeQuad.enabled = false;
            var fader = camGo.AddComponent<EomScreenFader>();
            fader.fadeQuad = fadeQuad;

            // ------------------------------------------------ systems
            var bootstrap = EomEditorKit.Node("Bootstrap", systems, Vector3.zero).AddComponent<EomBootstrap>();
            var flowGo = EomEditorKit.Node("GameFlow", systems, Vector3.zero);
            var flow = flowGo.AddComponent<EomGameFlowController>();
            var gateway = flowGo.AddComponent<EomNextTopicGateway>();
            var repo = EomEditorKit.Node("Progress", systems, Vector3.zero).AddComponent<EomProgressRepository>();
            var selGo = EomEditorKit.Node("VariantSelector", systems, Vector3.zero);
            var selector = selGo.AddComponent<EomVariantSelector>();
            var retry = selGo.AddComponent<EomRetryController>();
            selGo.AddComponent<EomHintController>();
            var assessment = EomEditorKit.Node("Assessment", systems, Vector3.zero).AddComponent<EomFinalAssessmentController>();
            var routerGo = EomEditorKit.Node("InputRouter", systems, Vector3.zero);
            var router = routerGo.AddComponent<EomInputRouter>();
            var snap = routerGo.AddComponent<EomBlockSnapController>();
            var recovery = routerGo.AddComponent<EomBlockRecovery>();
            var drag = routerGo.AddComponent<EomDesktopBlockDrag>();
            var stations = routerGo.AddComponent<EomPlayerStationController>();
            var modeVis = routerGo.AddComponent<EomModeVisibility>();
            var feedbackGo = EomEditorKit.Node("Feedback", systems, Vector3.zero);
            var comfort = feedbackGo.AddComponent<EomComfortSettings>();
            var haptics = feedbackGo.AddComponent<EomHapticFeedback>();
            feedbackGo.AddComponent<AudioSource>();
            var audioFx = feedbackGo.AddComponent<EomProceduralAudio>();
            var xrBridge = desktopFallback.AddComponent<EomXRInputBridge>();
            var desktop = desktopFallback.AddComponent<EomDesktopInputBridge>();
            var esGo = new GameObject("EventSystem", typeof(EventSystem));
            esGo.transform.SetParent(systems, false);
            var uiModule = esGo.AddComponent<InputSystemUIInputModule>();
            try { uiModule.AssignDefaultActions(); } catch (System.Exception e) { Debug.LogWarning("[Eom] default UI actions not assigned in batch: " + e.Message); }

            var assembly = l1.Root.gameObject.AddComponent<EomAssemblyController>();
            var escape = l2.Root.gameObject.AddComponent<EomEscapeController>();
            var gallery = l3.Root.gameObject.AddComponent<EomGalleryController>();
            var blasterGo = EomEditorKit.Node("BlasterController", l3.Root, Vector3.zero);
            var blaster = blasterGo.AddComponent<EomBlasterController>();
            var aim = blasterGo.AddComponent<LineRenderer>();
            aim.useWorldSpace = true; aim.positionCount = 2; aim.widthMultiplier = 0.006f; aim.sharedMaterial = EomEditorKit.M("aim");
            aim.shadowCastingMode = ShadowCastingMode.Off; aim.enabled = false;

            // ------------------------------------------------ wiring
            router.snap = snap; router.desktopDrag = drag; router.comfort = comfort; router.config = config; router.blockFacing = l1.Board; router.rayLines = rays; router.rayLength = 12f;
            snap.sockets = l1.Sockets; snap.blocks = l1.Blocks; snap.config = config; snap.comfort = comfort; snap.audioFx = audioFx; snap.haptics = haptics;
            recovery.snap = snap;
            drag.snap = snap; drag.workspace = l1.Board;
            haptics.comfort = comfort; audioFx.comfort = comfort;
            modeVis.router = router; modeVis.xrOnly = new[] { gloveL, gloveR }; modeVis.desktopOnly = new[] { desktopHands };
            stations.xrOrigin = origin.transform; stations.cameraTransform = camGo.transform; stations.fader = fader; stations.desktop = desktop; stations.comfort = comfort;
            // thumbstick walking and snap turning, so the learner can move around and explore in the headset
            var loco = origin.AddComponent<EomThumbstickLocomotion>();
            loco.xrOrigin = origin.transform; loco.head = camGo.transform;
            stations.anchors = stands; stations.adjustableHeights = new[] { l1.Board };
            xrBridge.router = router; xrBridge.leftController = left.transform; xrBridge.rightController = right.transform;
            desktop.router = router; desktop.viewCamera = camera; desktop.lookPivot = lookPivot.transform; desktop.eyeHeight = EyeHeight; desktop.startPitch = 8f;

            assembly.config = config; assembly.rows = l1.Rows; assembly.blocks = l1.Blocks.ToArray(); assembly.spawner = l1.Spawner; assembly.snap = snap; assembly.recovery = recovery;
            assembly.presenter = l1.Presenter; assembly.legend = l1.LegendPresenter; assembly.checkAllButton = l1.CheckAll; assembly.newSetupButton = l1.NewSetup; assembly.hintButton = l1.Hint; assembly.legendButton = l1.Legend;
            assembly.retry = retry; assembly.selector = selector; assembly.router = router; assembly.audioFx = audioFx;

            escape.config = config; escape.cards = l2.Cards; escape.workbench = l2.Workbench; escape.keypad = l2.Keypad; escape.hatch = l2.Hatch; escape.presenter = l2.Presenter; escape.hintButton = l2.Hint;
            escape.selector = selector; escape.retry = retry; escape.router = router; escape.audioFx = audioFx;
            l2.Workbench.escape = escape; l2.Keypad.escape = escape;

            gallery.config = config; gallery.targets = l3.Targets; gallery.presenter = l3.Presenter; gallery.nextButton = l3.Next; gallery.hintButton = l3.Hint;
            gallery.selector = selector; gallery.retry = retry; gallery.router = router; gallery.audioFx = audioFx;
            blaster.visualRoot = l3.BlasterInstance.transform; blaster.muzzle = l3.Muzzle; blaster.router = router; blaster.gallery = gallery; blaster.shots = l3.Shots;
            blaster.comfort = comfort; blaster.config = config; blaster.audioFx = audioFx; blaster.haptics = haptics; blaster.aimLine = aim;
            blaster.leftHandMount = mountL; blaster.rightHandMount = mountR; blaster.desktopMount = desktopMount; blaster.standMount = l3.StandMount;

            assessment.config = config; assessment.presenter = ui.Assessment; assessment.selector = selector; assessment.router = router; assessment.audioFx = audioFx;
            ui.Pause.viewCamera = camGo.transform; ui.Pause.comfort = comfort;
            gateway.nextTopicSceneName = config.nextTopicSceneName;

            flow.config = config; flow.repository = repo; flow.selector = selector; flow.retry = retry; flow.router = router; flow.stations = stations;
            flow.assembly = assembly; flow.escape = escape; flow.gallery = gallery; flow.assessment = assessment;
            flow.instructions = ui.Instructions; flow.levelResult = ui.Result; flow.pause = ui.Pause; flow.title = ui.Title; flow.recovery = recovery;
            flow.finalExit = exit; flow.gateway = gateway; flow.audioFx = audioFx; flow.popupAnchors = popups;
            bootstrap.flow = flow;

            // ------------------------------------------------ edit-time pose (what the scene shows before Play)
            l1.Spawner.Apply(EomAssemblyLayout.Generate(0, config.seed));
            for (int i = 0; i < 3; i++) { var def = config.escapeProblems[i]; l2.Cards[i].Show(def, def.variants[0]); l2.Cards[i].SetHighlighted(i == 0); }
            l2.Hatch.SetProgress(0, 3);
            l3.Presenter.SetProblem(config.galleryProblems[0].variants[0].text + "\nConstant acceleration. Choose the equation that uses these values directly.");
            for (int s = 0; s < 3; s++) l3.Targets[s].Assign((EomEquationId)s);
            ui.Instructions.PlaceAt(popups[0]);
            ui.Instructions.Show("9. EQUATIONS OF MOTION", "Complete the challenges in three levels to open the exit.", "START", null);
            exit.SetMessage("EXIT LOCKED", "FINISH THE FINAL CHECK");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, EomEditorPaths.ScenePath);
            AssetDatabase.SaveAssets();
            var info = new Info { ScenePath = EomEditorPaths.ScenePath, Guid = AssetDatabase.AssetPathToGUID(EomEditorPaths.ScenePath), Objects = root.GetComponentsInChildren<Transform>(true).Length };
            Debug.Log("[Eom] scene built: " + info.Objects + " objects under root, guid " + info.Guid);
            return info;
        }
    }
}