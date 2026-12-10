using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.UI;
using P = TeachingAndLearning.NonUniformMotionVR.EditorTools.SkyBridgePrefabFactory;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// The lesson's own XR rig with the installed XRI 3.5 / Input System APIs: XR Origin (floor tracking) with the one
    /// Main Camera (head pose driver, AudioListener, head-locked fade and vignette), two tracked controllers on the
    /// grip pose with ray interactors for world UI (trigger = press), simple controller proxies, one XR Interaction
    /// Manager and one EventSystem with XRUIInputModule. All actions come from Input/SkyBridge.inputactions. No
    /// locomotion providers: the lesson alone moves the origin along the lane. (At runtime the shared VRLaunch hook
    /// for this scene swaps the proxies for Quest controller models on the aim pose; the rays keep working.)
    /// </summary>
    public static class SkyBridgeXRBuilder
    {
        public sealed class Result
        {
            public XROrigin origin;
            public Camera camera;
            public Renderer fade, vignette;
            public XRRayInteractor[] rays;
            public SkyBridgeXRInputSource xrInput;
            public SkyBridgeDesktopInputSource desktopInput;
            public XRUIInputModule uiModule;
            public SkyBridgeXRModeSelector modeSelector;
        }

        public static Result Build(Transform player, Transform systems, SkyBridgeSettings settings)
        {
            var res = new Result();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(SkyBridgeEditorPaths.InputActions);
            if (actions == null) throw new System.IO.FileNotFoundException("Sky Bridge input actions missing", SkyBridgeEditorPaths.InputActions);
            var refs = AssetDatabase.LoadAllAssetsAtPath(SkyBridgeEditorPaths.InputActions).OfType<InputActionReference>().ToArray();
            InputActionReference Ref(string action)
            {
                var r = refs.FirstOrDefault(x => x.action != null && x.action.name == action);
                if (r == null) throw new System.InvalidOperationException("Input action reference not found: " + action);
                return r;
            }

            // ---- interaction manager and the one EventSystem
            new GameObject("XRInteractionManager", typeof(XRInteractionManager)).transform.SetParent(systems, false);
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
            es.transform.SetParent(systems, false);
            res.uiModule = es.GetComponent<XRUIInputModule>();
            res.uiModule.enableXRInput = true;
            res.uiModule.enableMouseInput = true;
            res.uiModule.enableTouchInput = false;
            res.uiModule.enableGamepadInput = false;
            res.uiModule.enableJoystickInput = false;

            // ---- origin and camera
            var originGo = new GameObject("XROrigin", typeof(XROrigin));
            originGo.transform.SetParent(player, false);
            var offset = new GameObject("CameraOffset");
            offset.transform.SetParent(originGo.transform, false);
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(TrackedPoseDriver));
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(offset.transform, false);
            camGo.transform.localPosition = new Vector3(0f, settings.eyeHeight, 0f);
            var cam = camGo.GetComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 600f;
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var urp = camGo.AddComponent<UniversalAdditionalCameraData>();
            urp.allowXRRendering = true;
            urp.renderPostProcessing = false;
            urp.antialiasing = AntialiasingMode.None;
            var head = camGo.GetComponent<TrackedPoseDriver>();
            head.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            head.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            head.positionInput = new InputActionProperty(Ref("Head Position"));
            head.rotationInput = new InputActionProperty(Ref("Head Rotation"));
            var origin = originGo.GetComponent<XROrigin>();
            origin.Camera = cam;
            origin.CameraFloorOffsetObject = offset;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            origin.CameraYOffset = settings.eyeHeight;
            res.origin = origin;
            res.camera = cam;

            var quad = SkyBridgeMeshFactory.Quad();
            var vignetteMat = SkyBridgeMaterialFactory.Overlay("SB_Vignette", SkyBridgeMaterialFactory.VignetteTexture(), 4000);
            var fadeMat = SkyBridgeMaterialFactory.Overlay("SB_Fade", null, 4001);
            var vig = P.MeshObject("ComfortVignette", camGo.transform, quad, vignetteMat, new Vector3(0f, 0f, 0.08f), new Vector3(0.36f, 0.36f, 1f), false);
            var fade = P.MeshObject("Fade", camGo.transform, quad, fadeMat, new Vector3(0f, 0f, 0.07f), new Vector3(0.5f, 0.5f, 1f), false);
            res.vignette = vig.GetComponent<Renderer>();
            res.fade = fade.GetComponent<Renderer>();
            res.vignette.enabled = false;
            res.fade.enabled = false;

            // ---- controllers
            var proxyBody = SkyBridgeMaterialFactory.Lit("SB_ControllerBody", new Color(0.12f, 0.13f, 0.16f), 0.5f);
            var proxyRing = SkyBridgeMaterialFactory.Lit("SB_ControllerRing", new Color(0.9f, 0.9f, 0.95f), 0.5f, new Color(0.4f, 0.6f, 0.9f));
            res.rays = new[]
            {
                Controller("LeftController", offset.transform, "Left", Ref("Left Position"), Ref("Left Rotation"), Ref("Left UI Press"), Ref("Left UI Press Value"), proxyBody, proxyRing),
                Controller("RightController", offset.transform, "Right", Ref("Right Position"), Ref("Right Rotation"), Ref("Right UI Press"), Ref("Right UI Press Value"), proxyBody, proxyRing),
            };

            // ---- input sources
            var xrIn = new GameObject("XRInput", typeof(SkyBridgeXRInputSource));
            xrIn.transform.SetParent(systems, false);
            res.xrInput = xrIn.GetComponent<SkyBridgeXRInputSource>();
            res.xrInput.actions = actions;
            var desk = new GameObject("DesktopFallback", typeof(SkyBridgeDesktopInputSource));
            desk.transform.SetParent(player, false);
            res.desktopInput = desk.GetComponent<SkyBridgeDesktopInputSource>();
            res.desktopInput.cameraTransform = camGo.transform;

            var modeGo = new GameObject("XRModeSelector", typeof(SkyBridgeXRModeSelector));
            modeGo.transform.SetParent(systems, false);
            var mode = modeGo.GetComponent<SkyBridgeXRModeSelector>();
            mode.settings = settings;
            mode.uiModule = res.uiModule;
            mode.xrInput = res.xrInput;
            mode.desktopInput = res.desktopInput;
            mode.rays = res.rays;
            res.modeSelector = mode;
            return res;
        }

        static XRRayInteractor Controller(string name, Transform parent, string hand, InputActionReference pos, InputActionReference rot,
                                          InputActionReference press, InputActionReference pressValue, Material body, Material ring)
        {
            var go = new GameObject(name, typeof(TrackedPoseDriver));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(hand == "Left" ? -0.2f : 0.2f, 1.1f, 0.3f);
            var tpd = go.GetComponent<TrackedPoseDriver>();
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            tpd.positionInput = new InputActionProperty(pos);
            tpd.rotationInput = new InputActionProperty(rot);

            // proxy model ("ControllerModel": hidden when the Quest controller models are installed)
            var model = new GameObject("ControllerModel");
            model.transform.SetParent(go.transform, false);
            P.MeshObject("Grip", model.transform, SkyBridgeMeshFactory.Cube(), body, new Vector3(0f, -0.03f, -0.02f), new Vector3(0.035f, 0.05f, 0.11f), false);
            P.MeshObject("Ring", model.transform, SkyBridgeMeshFactory.Cube(), ring, new Vector3(0f, 0.005f, 0.035f), new Vector3(0.07f, 0.012f, 0.07f), false);

            var rayGo = new GameObject(hand + "UIRay", typeof(LineRenderer), typeof(XRRayInteractor), typeof(XRInteractorLineVisual));
            rayGo.transform.SetParent(go.transform, false);
            var line = rayGo.GetComponent<LineRenderer>();
            line.widthMultiplier = 0.006f;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.sharedMaterial = SkyBridgeMaterialFactory.Lit("SB_Ray", Color.white, 0.2f, new Color(0.9f, 0.9f, 1f));
            var ray = rayGo.GetComponent<XRRayInteractor>();
            ray.lineType = XRRayInteractor.LineType.StraightLine;
            ray.maxRaycastDistance = 12f;
            ray.enableUIInteraction = true;
            ray.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.Unused;
            ray.activateInput.inputSourceMode = XRInputButtonReader.InputSourceMode.Unused;
            ray.uiPressInput.inputSourceMode = XRInputButtonReader.InputSourceMode.InputActionReference;
            ray.uiPressInput.inputActionReferencePerformed = press;
            ray.uiPressInput.inputActionReferenceValue = pressValue;
            ray.uiScrollInput.inputSourceMode = XRInputValueReader.InputSourceMode.Unused;
            var visual = rayGo.GetComponent<XRInteractorLineVisual>();
            visual.lineWidth = 0.006f;
            visual.validColorGradient = Gradient(new Color(1f, 0.82f, 0.3f, 1f), new Color(1f, 0.82f, 0.3f, 0.6f));
            visual.invalidColorGradient = Gradient(new Color(1f, 1f, 1f, 0.7f), new Color(1f, 1f, 1f, 0.05f));
            return ray;
        }

        static Gradient Gradient(Color a, Color b)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) }, new[] { new GradientAlphaKey(a.a, 0f), new GradientAlphaKey(b.a, 1f) });
            return g;
        }
    }
}
