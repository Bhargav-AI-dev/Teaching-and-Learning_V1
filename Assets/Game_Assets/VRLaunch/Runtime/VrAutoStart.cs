using UnityEngine;
using UnityEngine.XR.Management;

namespace TeachingAndLearning.VRLaunch
{
    /// <summary>
    /// Starts OpenXR before the first scene loads, for every scene in the project (Editor Play mode over Quest Link /
    /// Air Link, and PC builds). If a game already started XR, or no headset is connected, it does nothing and the
    /// desktop fallbacks keep working. Batch-mode runs (automated tests, builds) are skipped. Shared XR settings
    /// are not modified.
    /// </summary>
    public static class VrAutoStart
    {
        static bool ownsSession;

        /// <summary>True when this helper started the XR session (it will also stop it).</summary>
        public static bool OwnsSession { get { return ownsSession; } }

        /// <summary>Skip conditions, separated for tests.</summary>
        public static bool ShouldAttempt(bool batchMode, XRManagerSettings manager)
        {
            return !batchMode && manager != null && manager.activeLoader == null && manager.activeLoaders != null && manager.activeLoaders.Count > 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void StartBeforeFirstScene()
        {
            ownsSession = false;
            var general = XRGeneralSettings.Instance;
            var manager = general != null ? general.Manager : null;
            if (!ShouldAttempt(Application.isBatchMode, manager)) return;
            manager.InitializeLoaderSync();
            if (manager.activeLoader == null)
            {
                Debug.Log("[VR Launch] No headset found (check that Quest Link / Air Link is on and Meta Quest Link is the active OpenXR runtime). Running in desktop mode.");
                return;
            }
            manager.StartSubsystems();
            ownsSession = true;
            Application.quitting += Stop;
            Debug.Log("[VR Launch] VR started with " + manager.activeLoader.name + ". The headset shows the scene and the controllers are tracked.");
        }

        static void Stop()
        {
            Application.quitting -= Stop;
            if (!ownsSession) return;
            ownsSession = false;
            var general = XRGeneralSettings.Instance;
            var manager = general != null ? general.Manager : null;
            if (manager == null || manager.activeLoader == null) return;
            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }
    }
}