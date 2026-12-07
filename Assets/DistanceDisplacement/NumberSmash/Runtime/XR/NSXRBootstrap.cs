using System;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using TrackedPoseDriver = UnityEngine.InputSystem.XR.TrackedPoseDriver;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Holds references into the XRI Starter Assets rig and enforces the lesson's locomotion policy at runtime: every XRI
    /// locomotion provider except snap turn is disabled (guided track movement replaces continuous move and teleport).
    /// Also detects whether the headset is really tracking. When it is not (no headset, Quest Link idle, headset not worn, camera
    /// stuck on the floor) the rig enters "desktop mode": the Camera Offset is raised so the eye sits at a 1.6 m standing
    /// height, untracked controller models are hidden so they cannot cover the view, and NSDesktopControls takes over.
    /// As soon as real tracking returns, everything is handed back to the headset.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class NSXRBootstrap : MonoBehaviour
    {
        public XROrigin origin;
        public Camera head;
        public Transform leftController;
        public Transform rightController;
        public SnapTurnProvider snapTurn;

        [Header("Untracked / desktop fallback")]
        [Tooltip("Eye height used while the headset is not tracking.")]
        public float fallbackEyeHeight = 1.6f;
        [Tooltip("A tracked camera lower than this (local, above the floor) is treated as not tracking.")]
        public float minTrackedHeight = 0.5f;
        [Tooltip("Seconds tracking must be stable before switching mode (avoids flicker).")]
        public float switchDelay = 0.5f;
        [Tooltip("Never use the desktop fallback (e.g. for a headset-only build).")]
        public bool disableDesktopFallback;

        TrackedPoseDriver headDriver;
        float stateSince;
        bool lastTrackedSample;
        float desktopPitch;
        readonly List<Renderer> hiddenRenderers = new List<Renderer>();
        readonly List<bool> hiddenWasEnabled = new List<bool>();

        /// <summary>True while the headset is not tracking and the desktop fallback drives the view.</summary>
        public bool DesktopMode { get; private set; }
        /// <summary>Raised when DesktopMode changes (argument: new DesktopMode).</summary>
        public event Action<bool> ModeChanged;

        public Transform RigRoot { get { return origin != null ? origin.transform : transform; } }
        public Transform Head { get { return head != null ? head.transform : (origin != null && origin.Camera != null ? origin.Camera.transform : transform); } }
        Transform CameraOffset { get { return origin != null && origin.CameraFloorOffsetObject != null ? origin.CameraFloorOffsetObject.transform : null; } }

        void Awake()
        {
            EnforceLocomotionPolicy();
            if (head != null) headDriver = head.GetComponent<TrackedPoseDriver>();
            // decide immediately so the very first frame already has a sensible eye height
            lastTrackedSample = HeadTracked();
            stateSince = Time.unscaledTime;
            if (!lastTrackedSample && !disableDesktopFallback) SetDesktopMode(true);
        }

        /// <summary>Disables continuous move, continuous turn, teleport, climb, grab-move, gravity and jump; keeps snap turn.</summary>
        public void EnforceLocomotionPolicy()
        {
            if (origin == null) return;
            foreach (var provider in origin.GetComponentsInChildren<LocomotionProvider>(true))
            {
                if (provider == null) continue;
                if (provider is SnapTurnProvider) { provider.enabled = true; continue; }
                provider.enabled = false;
            }
            foreach (var ray in origin.GetComponentsInChildren<XRRayInteractor>(true))
                if (ray != null && ray.gameObject.name.Contains("Teleport")) ray.gameObject.SetActive(false);
            var cc = origin.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
        }

        /// <summary>True when the HMD reports position tracking and sits at a plausible height above the floor.</summary>
        public bool HeadTracked()
        {
            if (head == null || !XRSettings.isDeviceActive) return false;
            if (headDriver != null)
            {
                var state = headDriver.trackingStateInput.action;
                if (state != null && state.enabled && state.controls.Count > 0 && (state.ReadValue<int>() & 1) == 0) return false;
            }
            return head.transform.localPosition.y >= minTrackedHeight;
        }

        void LateUpdate()
        {
            bool tracked = HeadTracked();
            if (tracked != lastTrackedSample) { lastTrackedSample = tracked; stateSince = Time.unscaledTime; }
            bool wantDesktop = !tracked && !disableDesktopFallback;
            if (wantDesktop != DesktopMode && Time.unscaledTime - stateSince >= switchDelay) SetDesktopMode(wantDesktop);
            if (DesktopMode)
            {
                ApplyFallbackPose();
                // other scripts (e.g. VRLaunch's controller visibility) may switch models back on: keep them hidden
                for (int i = 0; i < hiddenRenderers.Count; i++)
                    if (hiddenRenderers[i] != null && hiddenRenderers[i].enabled) hiddenRenderers[i].enabled = false;
            }
        }

        void SetDesktopMode(bool value)
        {
            DesktopMode = value;
            if (value)
            {
                HideControllerModels();
                ApplyFallbackPose();
                Debug.Log("[Number Smash] Headset not tracking: desktop fallback on (eye height " + fallbackEyeHeight + " m, keyboard/mouse controls).");
            }
            else
            {
                RestoreControllerModels();
                var offset = CameraOffset;
                if (offset != null)
                {
                    float y = origin.CurrentTrackingOriginMode == TrackingOriginModeFlags.Floor ? 0f : origin.CameraYOffset;
                    offset.localPosition = new Vector3(offset.localPosition.x, y, offset.localPosition.z);
                    offset.localRotation = Quaternion.identity;
                }
                desktopPitch = 0f;
                Debug.Log("[Number Smash] Headset tracking: desktop fallback off.");
            }
            if (ModeChanged != null) ModeChanged(value);
        }

        /// <summary>Keeps the eye at the fallback height whatever the (untracked) camera pose reports.</summary>
        void ApplyFallbackPose()
        {
            var offset = CameraOffset;
            if (offset == null || head == null) return;
            float camLocalY = head.transform.localPosition.y;
            offset.localPosition = new Vector3(offset.localPosition.x, fallbackEyeHeight - camLocalY, offset.localPosition.z);
            offset.localRotation = Quaternion.Euler(desktopPitch, 0f, 0f);
        }

        /// <summary>Desktop look: yaw turns the rig, pitch tilts the camera offset (desktop mode only).</summary>
        public void DesktopLook(float yawDelta, float pitchDelta)
        {
            if (!DesktopMode) return;
            RigRoot.Rotate(0f, yawDelta, 0f, Space.World);
            desktopPitch = Mathf.Clamp(desktopPitch + pitchDelta, -60f, 60f);
        }

        void HideControllerModels()
        {
            hiddenRenderers.Clear();
            hiddenWasEnabled.Clear();
            foreach (var c in new[] { leftController, rightController })
            {
                if (c == null) continue;
                foreach (var r in c.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    hiddenWasEnabled.Add(r.enabled);
                    r.enabled = false;
                    hiddenRenderers.Add(r);
                }
            }
        }

        void RestoreControllerModels()
        {
            for (int i = 0; i < hiddenRenderers.Count; i++)
                if (hiddenRenderers[i] != null) hiddenRenderers[i].enabled = hiddenWasEnabled[i];
            hiddenRenderers.Clear();
            hiddenWasEnabled.Clear();
        }

        /// <summary>Places the rig root on the track without measuring anything (round start / reset only).</summary>
        public void PlaceRig(Vector3 position)
        {
            RigRoot.position = position;
        }

        /// <summary>Turns the rig so the headset looks along worldYaw (degrees) without changing the headset's own tracking.</summary>
        public void FaceYaw(float worldYaw)
        {
            var root = RigRoot;
            var headLocal = Quaternion.Inverse(root.rotation) * Head.rotation;
            float headYaw = headLocal.eulerAngles.y;
            root.rotation = Quaternion.Euler(0f, worldYaw - headYaw, 0f);
        }
    }
}
