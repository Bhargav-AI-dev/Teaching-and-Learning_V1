using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using P = TeachingAndLearning.VelocityVR.EditorTools.VelocityProceduralEnvironmentBuilder;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>
    /// Fixed first-person rig: XR Origin from installed package components only (no locomotion, no sample art),
    /// tracked controllers with procedural controller + glove visuals, a left ray, and the desktop fallback rig.
    /// </summary>
    public static class VelocityPlayerRigBuilder
    {
        public sealed class Rig
        {
            public Transform origin, cameraOffset, left, right;
            public Camera head;
            public MonoBehaviour xrInput;
            public VelocityDesktopTrainControlInput desktop;
            public VelocityPlayerMover mover;
        }

        static InputActionProperty Action(string name, string binding, string control)
        {
            var a = new InputAction(name, InputActionType.Value, binding, expectedControlType: control);
            return new InputActionProperty(a);
        }

        static void Tracked(GameObject go, string device)
        {
            var tpd = go.GetComponent<TrackedPoseDriver>();
            if (tpd == null) tpd = go.AddComponent<TrackedPoseDriver>();
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            bool hmd = device == "HMD";
            tpd.positionInput = Action(go.name + " Position", hmd ? "<XRHMD>/centerEyePosition" : "<XRController>{" + device + "}/devicePosition", "Vector3");
            tpd.rotationInput = Action(go.name + " Rotation", hmd ? "<XRHMD>/centerEyeRotation" : "<XRController>{" + device + "}/deviceRotation", "Quaternion");
            tpd.trackingStateInput = Action(go.name + " Tracking State", hmd ? "<XRHMD>/trackingState" : "<XRController>{" + device + "}/trackingState", "Integer");
        }

        public static Rig Build(Transform player, GameObject existingCamera, P.Palette p, InputActionAsset actions)
        {
            var rig = new Rig();
            var originGo = new GameObject("XROrigin");
            originGo.transform.SetParent(player, false);
            originGo.transform.position = VelocityLayout.StartPosition;
            originGo.transform.rotation = Quaternion.Euler(0f, VelocityLayout.StartYaw, 0f);
            var offset = new GameObject("CameraOffset");
            offset.transform.SetParent(originGo.transform, false);

            var cameraGo = existingCamera != null ? existingCamera : new GameObject("Main Camera");
            cameraGo.name = "Main Camera";
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetParent(offset.transform, false);
            cameraGo.transform.localPosition = new Vector3(0f, VelocityLayout.EyeHeight, 0f);
            cameraGo.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            var cam = cameraGo.GetComponent<Camera>();
            if (cam == null) cam = cameraGo.AddComponent<Camera>();
            if (cameraGo.GetComponent<AudioListener>() == null) cameraGo.AddComponent<AudioListener>();
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 2500f;
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.cullingMask = ~0;
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = false;
            camData.antialiasing = AntialiasingMode.None;
            Tracked(cameraGo, "HMD");

#if VELOCITY_XR_CORE_UTILS
            var xrOrigin = originGo.AddComponent<Unity.XR.CoreUtils.XROrigin>();
            xrOrigin.Camera = cam;
            xrOrigin.CameraFloorOffsetObject = offset;
            xrOrigin.RequestedTrackingOriginMode = Unity.XR.CoreUtils.XROrigin.TrackingOriginMode.Floor;
            xrOrigin.CameraYOffset = VelocityLayout.EyeHeight;
#endif
            rig.origin = originGo.transform;
            rig.cameraOffset = offset.transform;
            rig.head = cam;

            // tracked controllers with procedural visuals (no external art)
            rig.left = BuildController(originGo.transform, "LeftController", "LeftHand", true, p, out var leftVisual, out var ray, out var hit);
            rig.right = BuildController(originGo.transform, "RightController", "RightHand", false, p, out var rightVisual, out _, out _);

#if VELOCITY_XR_PACKAGES
            var xr = originGo.AddComponent<VelocityXRTrainControlInput>();
            VelocityWiring.Set(xr, "actions", actions);
            VelocityWiring.Set(xr, "leftController", rig.left);
            VelocityWiring.Set(xr, "rightController", rig.right);
            VelocityWiring.Set(xr, "rayLine", ray);
            VelocityWiring.Set(xr, "rayHitMarker", hit);
            VelocityWiring.SetArray(xr, "xrVisuals", new Object[] { leftVisual, rightVisual });
            rig.xrInput = xr;
#endif
            leftVisual.SetActive(false);
            rightVisual.SetActive(false);
            ray.enabled = false;

            // desktop fallback
            var desktopGo = new GameObject("DesktopFallbackRig");
            desktopGo.transform.SetParent(player, false);
            var hands = new GameObject("DesktopHands");
            hands.transform.SetParent(cameraGo.transform, false);
            var lh = new GameObject("DesktopLeft");
            lh.transform.SetParent(hands.transform, false);
            lh.transform.localPosition = new Vector3(-0.34f, -0.3f, 0.45f);
            lh.transform.localRotation = Quaternion.Euler(-10f, 12f, 0f);
            P.Controller(lh.transform, p, true);
            P.Glove(lh.transform, p, true);
            var rh = new GameObject("DesktopRight");
            rh.transform.SetParent(hands.transform, false);
            rh.transform.localPosition = new Vector3(0.34f, -0.3f, 0.45f);
            rh.transform.localRotation = Quaternion.Euler(-10f, -12f, 0f);
            P.Controller(rh.transform, p, false);
            P.Glove(rh.transform, p, false);
            hands.SetActive(false);
            var desktop = desktopGo.AddComponent<VelocityDesktopTrainControlInput>();
            desktop.Configure(cam, hands, originGo.transform);
            rig.desktop = desktop;
            rig.mover = originGo.AddComponent<VelocityPlayerMover>();
            rig.mover.Configure(originGo.transform, cam.transform);
            return rig;
        }

        static void HandLabel(Transform parent, string text)
        {
            var holder = new GameObject("HandLabel");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = new Vector3(0f, 0.085f, 0.0f);
            holder.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            VelocityUIFactory.AddPanelBody(holder.transform, new Vector2(0.19f, 0.08f), VelocityUIFactory.Charcoal, VelocityAssetFactory.Hex(0x2CCBEA), 0.004f, 0.004f);
            VelocityUIFactory.Text(holder.transform, "Text", text, new Vector3(0f, 0f, -0.004f), new Vector2(0.18f, 0.075f), 0.0125f, Color.white, TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold);
        }

        static Transform BuildController(Transform parent, string name, string hand, bool left, P.Palette p, out GameObject visualRoot, out LineRenderer ray, out Transform hit)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(left ? -0.2f : 0.2f, 1.1f, 0.3f);
            // Direct children of XROrigin as the plan's hierarchy requires; with the Floor tracking origin the camera
            // offset is zero, so controller poses share the head's tracking space.
            Tracked(go, hand);
            visualRoot = new GameObject("Visuals");
            visualRoot.transform.SetParent(go.transform, false);
            P.Controller(visualRoot.transform, p, left);
            P.Glove(visualRoot.transform, p, left);
            HandLabel(visualRoot.transform, left ? "TRIGGER = press buttons\nSTICK = step around\nMENU = pause" : "TRIGGER = press buttons\nor STICK = speed\nA = START  B = REV");
            var rayGo = new GameObject("Ray");
            rayGo.transform.SetParent(go.transform, false);
            ray = rayGo.AddComponent<LineRenderer>();
            ray.positionCount = 2;
            ray.useWorldSpace = true;
            ray.widthMultiplier = 0.006f;
            ray.sharedMaterial = p.rayLine;
            ray.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ray.receiveShadows = false;
            var marker = P.Place("RayHit", go.transform, P.Sphere, VelocityUIFactory.UIColor(Color.white), Vector3.zero, Quaternion.identity, Vector3.one * 0.02f, false, false);
            marker.gameObject.SetActive(false);
            hit = marker.transform;
            if (!left) { Object.DestroyImmediate(rayGo); ray = null; Object.DestroyImmediate(marker.gameObject); hit = null; }
            return go.transform;
        }
    }
}