using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.XR;

namespace TeachingAndLearning.VRLaunch
{
    /// <summary>
    /// Shows a controller model only while that Quest controller is tracked, so the model appears when the controller is picked up
    /// and follows it exactly (the parent's tracked pose driver moves it). Tracking is read from the parent's own pose inputs, the
    /// ones that move it; XRController.leftHand/rightHand is only a fallback, because over Link it can name a different device or
    /// never set isTracked, which left the models hidden in a headset.
    /// </summary>
    public sealed class QuestControllerVisibility : MonoBehaviour
    {
        public bool left;

        readonly List<Renderer> renderers = new List<Renderer>();
        TrackedPoseDriver driver;
        bool shown = true;

        void Awake()
        {
            GetComponentsInChildren(true, renderers);
            driver = GetComponentInParent<TrackedPoseDriver>();
        }

        bool Tracked()
        {
            if (driver != null)
            {
                var state = driver.trackingStateInput.action;
                // InputTrackingState: Position = 1, Rotation = 2
                if (state != null && state.controls.Count > 0 && (state.ReadValue<int>() & 3) != 0) return true;
                var pos = driver.positionInput.action;
                if (pos != null && pos.controls.Count > 0 && pos.ReadValue<Vector3>() != Vector3.zero) return true;
            }
            var device = left ? XRController.leftHand : XRController.rightHand;
            return device != null && device.added && device.isTracked.isPressed;
        }

        void LateUpdate()
        {
            bool tracked = Tracked();
            if (tracked == shown) return;
            shown = tracked;
            foreach (var r in renderers) if (r != null) r.enabled = tracked;
        }
    }
}
