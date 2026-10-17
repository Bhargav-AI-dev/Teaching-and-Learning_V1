using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Detects whether an XR headset is actually running and switches presentation (controller proxies and
    /// head tracking vs desktop hands). An XR loader failure simply leaves the desktop presentation active.</summary>
    public sealed class UniformMotionXRModeSelector : MonoBehaviour
    {
        [SerializeField] internal GameObject[] xrOnly = new GameObject[0];
        [SerializeField] internal GameObject[] desktopOnly = new GameObject[0];
        [SerializeField] internal Behaviour[] xrTrackingBehaviours = new Behaviour[0];

        bool? applied;

        public bool XRActive { get; private set; }

        public static bool IsXRUsable()
        {
            try { return UnityEngine.XR.XRSettings.enabled && UnityEngine.XR.XRSettings.isDeviceActive; }
            catch (System.Exception) { return false; }
        }

        public void Apply(bool xr)
        {
            if (applied.HasValue && applied.Value == xr) return;
            applied = xr;
            XRActive = xr;
            for (int i = 0; i < xrOnly.Length; i++) if (xrOnly[i] != null) xrOnly[i].SetActive(xr);
            for (int i = 0; i < desktopOnly.Length; i++) if (desktopOnly[i] != null) desktopOnly[i].SetActive(!xr);
            for (int i = 0; i < xrTrackingBehaviours.Length; i++) if (xrTrackingBehaviours[i] != null) xrTrackingBehaviours[i].enabled = xr;
        }
    }
}