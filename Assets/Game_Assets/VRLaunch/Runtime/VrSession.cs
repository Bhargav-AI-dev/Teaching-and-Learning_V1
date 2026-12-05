using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace TeachingAndLearning.VRLaunch
{
    /// <summary>
    /// One answer to "is a real headset in use?". XRSettings.isDeviceActive only turns true once the OpenXR session is
    /// focused, which takes a few seconds after Play; an initialised OpenXR loader already means a headset was found.
    /// </summary>
    public static class VrSession
    {
        public static bool HeadsetPresent
        {
            get
            {
                if (XRSettings.isDeviceActive) return true;
                var general = XRGeneralSettings.Instance;
                var loader = general != null && general.Manager != null ? general.Manager.activeLoader : null;
                return loader != null && !loader.name.Contains("Simulation");
            }
        }

        /// <summary>Switches off every XR Device / Interaction Simulator, active or not, in the loaded scenes.</summary>
        public static int DisableSimulators()
        {
            int n = 0;
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mb == null) continue;
                string type = mb.GetType().Name;
                if (type != "XRDeviceSimulator" && type != "XRInteractionSimulator") continue;
                if (mb.gameObject.activeSelf) { mb.gameObject.SetActive(false); n++; }
            }
            return n;
        }
    }
}
