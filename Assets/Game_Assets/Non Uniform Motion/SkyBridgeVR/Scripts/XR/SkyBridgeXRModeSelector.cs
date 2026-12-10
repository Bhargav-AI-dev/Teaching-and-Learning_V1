using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Chooses headset or desktop testing mode. With an active XR display (or a tracked HMD) the controller rays and
    /// buttons drive the lesson and mouse UI input is off. Without one, the same single camera becomes a desktop
    /// view at eye height with mouse clicks and keyboard keys. The OpenXR session can come up late (or be restarted),
    /// so a headset that appears at any time switches to headset mode; dropping back to desktop happens only in the
    /// first few seconds, so a headset taken off mid-lesson keeps its controller rays.
    /// </summary>
    public sealed class SkyBridgeXRModeSelector : MonoBehaviour
    {
        public SkyBridgeSettings settings;
        public XRUIInputModule uiModule;
        public SkyBridgeXRInputSource xrInput;
        public SkyBridgeDesktopInputSource desktopInput;
        public XRRayInteractor[] rays = new XRRayInteractor[0];
        public GameObject[] xrOnly = new GameObject[0];
        public float recheckSeconds = 6f;

        float until, nextCheck;
        bool? applied;

        public bool XRActive { get; private set; }

        public static bool HeadsetPresent()
        {
            try { if (UnityEngine.XR.XRSettings.isDeviceActive) return true; } catch { }
            var hmd = InputSystem.GetDevice<XRHMD>();
            return hmd != null && hmd.added;
        }

        void Start()
        {
            until = Time.unscaledTime + recheckSeconds;
            Apply(HeadsetPresent());
        }

        void Update()
        {
            bool early = Time.unscaledTime <= until;
            if (!early)
            {
                if (applied == true || Time.unscaledTime < nextCheck) return;
                nextCheck = Time.unscaledTime + 0.5f;
            }
            bool xr = HeadsetPresent();
            if (applied != xr && (xr || early)) Apply(xr);
        }

        public void Apply(bool xr)
        {
            applied = xr;
            XRActive = xr;
            if (uiModule != null)
            {
                uiModule.enableXRInput = xr;
                uiModule.enableMouseInput = !xr;
            }
            if (xrInput != null) xrInput.xrActive = xr;
            if (desktopInput != null) desktopInput.Activate(!xr, settings != null ? settings.eyeHeight : 1.6f);
            foreach (var r in rays) if (r != null) r.gameObject.SetActive(xr);
            foreach (var g in xrOnly) if (g != null) g.SetActive(xr);
            Debug.Log("[Sky Bridge] " + (xr ? "Headset mode: controller rays and buttons." : "Desktop testing mode: mouse clicks and keys (not the intended VR experience)."));
        }
    }
}
