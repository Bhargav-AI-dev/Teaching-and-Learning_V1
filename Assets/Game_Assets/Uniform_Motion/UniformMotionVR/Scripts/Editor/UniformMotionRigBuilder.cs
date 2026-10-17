using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using L = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionLayout;
using MF = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionMaterialFactory;
using MK = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionMeshKit;
using PF = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionPrefabFactory;
using UI = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionUIKit;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>Fixed first-person rig: XR Origin (no locomotion), tracked controllers with white glove proxies and a
    /// pointer ray, plus the desktop fallback (camera at standing eye height, big cartoon gloves at the lower edge).</summary>
    public static class UniformMotionRigBuilder
    {
        public sealed class Rig
        {
            public Transform origin, cameraOffset, left, right, desktopHold, desktopHands;
            public Camera head;
            public MonoBehaviour xrInput;
            public UniformMotionDesktopInputSource desktop;
            public GameObject[] xrOnly;
            public Behaviour[] tracking;
            public UniformLocomotion locomotion;
        }

        static InputActionProperty Action(string name, string binding, string control)
        {
            return new InputActionProperty(new InputAction(name, InputActionType.Value, binding, expectedControlType: control));
        }

        static TrackedPoseDriver Tracked(GameObject go, string device)
        {
            var tpd = go.GetComponent<TrackedPoseDriver>() ?? go.AddComponent<TrackedPoseDriver>();
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            bool hmd = device == "HMD";
            tpd.positionInput = Action(go.name + " Position", hmd ? "<XRHMD>/centerEyePosition" : "<XRController>{" + device + "}/devicePosition", "Vector3");
            tpd.rotationInput = Action(go.name + " Rotation", hmd ? "<XRHMD>/centerEyeRotation" : "<XRController>{" + device + "}/deviceRotation", "Quaternion");
            tpd.trackingStateInput = Action(go.name + " Tracking State", hmd ? "<XRHMD>/trackingState" : "<XRController>{" + device + "}/trackingState", "Integer");
            return tpd;
        }

        public static Rig Build(Transform player, GameObject existingCamera, InputActionAsset actions, GameObject handPrefabL, GameObject handPrefabR)
        {
            var rig = new Rig();
            var originGo = UI.Node("XROrigin", player, Vector3.zero);
            var offset = UI.Node("CameraOffset", originGo.transform, Vector3.zero);
            var camGo = existingCamera != null ? existingCamera : new GameObject("Main Camera");
            camGo.name = "Main Camera";
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(offset.transform, false);
            camGo.transform.localPosition = new Vector3(0f, L.EyeHeight, 0f);
            camGo.transform.localRotation = Quaternion.Euler(L.DesignPitch, 0f, 0f);
            var cam = camGo.GetComponent<Camera>() ?? camGo.AddComponent<Camera>();
            if (camGo.GetComponent<AudioListener>() == null) camGo.AddComponent<AudioListener>();
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 600f;
            cam.fieldOfView = L.DesignFov;
            cam.clearFlags = CameraClearFlags.Skybox;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            var camTpd = Tracked(camGo, "HMD");
#if UNIFORM_MOTION_XR_CORE_UTILS
            var xrOrigin = originGo.AddComponent<Unity.XR.CoreUtils.XROrigin>();
            xrOrigin.Camera = cam;
            xrOrigin.CameraFloorOffsetObject = offset;
            xrOrigin.RequestedTrackingOriginMode = Unity.XR.CoreUtils.XROrigin.TrackingOriginMode.Floor;
            xrOrigin.CameraYOffset = L.EyeHeight;
#endif
            rig.origin = originGo.transform;
            rig.cameraOffset = offset.transform;
            rig.head = cam;

            var left = UI.Node("LeftController", originGo.transform, new Vector3(-0.22f, 1.1f, 0.3f));
            var right = UI.Node("RightController", originGo.transform, new Vector3(0.22f, 1.1f, 0.3f));
            var lt = Tracked(left, "LeftHand");
            var rt = Tracked(right, "RightHand");
            // Hand visuals are smoothed followers of the raw tracked controllers (no jitter); the ray and a held
            // ball ride on these smoothed hands.
            var lv = UI.Node("LeftHandSmoothed", originGo.transform, left.transform.localPosition);
            var rv = UI.Node("RightHandSmoothed", originGo.transform, right.transform.localPosition);
            var lf = lv.AddComponent<UniformSmoothFollow>();
            lf.target = left.transform;
            var rf = rv.AddComponent<UniformSmoothFollow>();
            rf.target = right.transform;
            PF.Instantiate(handPrefabL, lv.transform, "Visuals");
            PF.Instantiate(handPrefabR, rv.transform, "Visuals");
            var lHold = UI.Node("HoldPoint", lv.transform, new Vector3(0f, -0.02f, 0.07f));
            var rHold = UI.Node("HoldPoint", rv.transform, new Vector3(0f, -0.02f, 0.07f));
            var rayGo = UI.Node("PointerRay", originGo.transform, Vector3.zero);
            var ray = rayGo.AddComponent<LineRenderer>();
            ray.positionCount = 2;
            ray.useWorldSpace = true;
            ray.widthMultiplier = 0.006f;
            ray.sharedMaterial = MF.Materials().ray;
            ray.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var hit = UI.Place("RayHit", originGo.transform, MK.Sphere, MF.UIColor(Color.white), Vector3.zero, Quaternion.identity, Vector3.one * 0.025f);
            hit.gameObject.SetActive(false);
            rig.left = left.transform;
            rig.right = right.transform;
            rig.xrOnly = new[] { lv, rv, rayGo };
            rig.tracking = new Behaviour[] { camTpd, lt, rt };
#if UNIFORM_MOTION_XR_PACKAGES
            var xr = originGo.AddComponent<UniformMotionXRInputSource>();
            xr.actions = actions;
            xr.leftController = left.transform;
            xr.rightController = right.transform;
            xr.leftSmoothed = lv.transform;
            xr.rightSmoothed = rv.transform;
            xr.leftHold = lHold.transform;
            xr.rightHold = rHold.transform;
            xr.rayLine = ray;
            xr.rayHitMarker = hit.transform;
            xr.xrVisuals = new[] { lv, rv, rayGo };
            rig.xrInput = xr;
#endif
            lv.SetActive(false);
            rv.SetActive(false);
            rayGo.SetActive(false);

            // desktop fallback: big white gloves at the lower edge, the left one carries the ball (like the reference)
            var desktopGo = UI.Node("DesktopFallback", player, Vector3.zero);
            var hands = UI.Node("DesktopHands", camGo.transform, Vector3.zero);
            var lh = UI.Node("DesktopLeftHand", hands.transform, new Vector3(-0.36f, -0.27f, 0.5f), Quaternion.Euler(-28f, 18f, -8f));
            PF.Glove(lh.transform, true, 1.5f);
            var rh = UI.Node("DesktopRightHand", hands.transform, new Vector3(0.52f, -0.35f, 0.48f), Quaternion.Euler(-18f, -22f, 10f));
            PF.Glove(rh.transform, false, 1.5f);
            PF.Controller(rh.transform, false).transform.localScale = Vector3.one * 1.5f;
            var hold = UI.Node("DesktopHoldAnchor", hands.transform, new Vector3(-0.3f, -0.2f, 0.56f));
            hands.SetActive(false);
            var desktop = desktopGo.AddComponent<UniformMotionDesktopInputSource>();
            desktop.viewCamera = cam;
            desktop.standingAnchor = originGo.transform;
            desktop.holdAnchor = hold.transform;
            desktop.desktopHands = hands;
            desktop.eyeHeight = L.EyeHeight;
            desktop.startPitch = L.DesignPitch;
            rig.desktop = desktop;
            rig.desktopHold = hold.transform;
            rig.desktopHands = hands.transform;
            var loco = player.gameObject.AddComponent<UniformLocomotion>();
            loco.origin = originGo.transform;
            loco.head = cam.transform;
            rig.locomotion = loco;
            return rig;
        }
    }
}