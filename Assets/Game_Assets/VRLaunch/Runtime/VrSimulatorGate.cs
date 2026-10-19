using UnityEngine;
using UnityEngine.XR;

namespace TeachingAndLearning.VRLaunch
{
    /// <summary>
    /// Keeps the XR Device Simulator OFF while a real headset is running (the simulator removes other HMD devices, which
    /// would freeze head tracking) and turns it ON for desktop testing when no headset is present.
    /// The simulator object should be saved inactive in the scene.
    /// </summary>
    [DefaultExecutionOrder(-32000)]
    public sealed class VrSimulatorGate : MonoBehaviour
    {
        public GameObject simulator;

        /// <summary>Test hook; null means "ask XRSettings".</summary>
        public static System.Func<bool> HeadsetOverride;

        public static bool HeadsetActive { get { return HeadsetOverride != null ? HeadsetOverride() : XRSettings.isDeviceActive; } }

        public bool SimulatorEnabled { get; private set; }

        void Awake()
        {
            if (simulator == null) return;
            SimulatorEnabled = !HeadsetActive;
            simulator.SetActive(SimulatorEnabled);
            Debug.Log(SimulatorEnabled ? "[VR Launch] No headset: XR Device Simulator enabled for desktop testing." : "[VR Launch] Headset detected: XR Device Simulator kept off.");
        }
    }
}