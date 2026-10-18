// PlatformModeSwitcher: VR first. Auto = a real headset (XR display running) uses the XR Origin; with no headset the
// XR Origin is driven by the XR Device Simulator so every VR interaction (grab, throw, poke, ray, move, teleport) can be
// played in the Editor. Desktop = optional mouse-hand mode. Re-checks for a late headset for a moment after start.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace SpeedParcelSort
{
    public class PlatformModeSwitcher : MonoBehaviour
    {
        public enum Mode { Auto, Desktop, XR, Simulator }
        public Mode mode = Mode.Auto;
        public GameObject xrOrigin;
        public GameObject desktopRig;
        public GameObject simulator;
        public Camera xrCamera;
        public Camera desktopCamera;
        public XRHandInput xrInput;
        public MouseHandInput mouseInput;

        public static bool IsXR { get; private set; }
        public static Mode Active { get; private set; }
        static readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();

        public static bool XRDisplayRunning()
        {
            displays.Clear();
            SubsystemManager.GetSubsystems(displays);
            for (int i = 0; i < displays.Count; i++) if (displays[i].running) return true;
            return false;
        }

        public Mode Decide()
        {
            if (mode != Mode.Auto) return mode;
            if (XRDisplayRunning()) return Mode.XR;
            // headless batch runs have no keyboard/mouse devices for the simulator, so they fall back to the mouse rig
            return simulator && !Application.isBatchMode ? Mode.Simulator : Mode.Desktop;
        }

        void Awake() { Apply(Decide()); }

        IEnumerator Start()
        {
            float until = Time.unscaledTime + 2f;
            while (Time.unscaledTime < until)
            {
                if (mode == Mode.Auto && Active == Mode.Simulator && XRDisplayRunning()) Apply(Mode.XR);
                yield return null;
            }
        }

        public void Apply(bool xr) { Apply(xr ? Mode.XR : Mode.Desktop); }

        public void Apply(Mode m)
        {
            Active = m;
            IsXR = m != Mode.Desktop;
            if (simulator) simulator.SetActive(m == Mode.Simulator);
            if (xrOrigin) xrOrigin.SetActive(IsXR);
            if (desktopRig) desktopRig.SetActive(!IsXR);
            HapticsService.input = IsXR ? (IHandInput)xrInput : mouseInput;
            if (GameManager.Instance) GameManager.Instance.SetActiveCamera(IsXR ? xrCamera : desktopCamera);
        }
    }
}