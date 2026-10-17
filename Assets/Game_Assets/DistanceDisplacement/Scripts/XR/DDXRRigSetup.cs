using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace DistanceDisplacement
{
    /// <summary>
    /// Starts OpenXR if no session is running yet, places the rig, and offers haptics. With no headset the
    /// desktop fallback takes over automatically.
    /// </summary>
    public sealed class DDXRRigSetup : MonoBehaviour
    {
        public XRManagerSettings fallbackManager;
        public XROrigin origin;
        public Camera eye;
        XRManagerSettings manager;
        bool ownsSession;

        public static bool IsXR => XRSettings.isDeviceActive;

        IEnumerator Start()
        {
            if (Application.isBatchMode) yield break;
            manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : fallbackManager;
            if (manager == null || manager.activeLoader != null) yield break;
            yield return manager.InitializeLoader();
            if (manager.activeLoader == null)
            {
                Debug.Log("[DD] No OpenXR headset found. Desktop mode: WASD, right-drag to look, click, keys 1-4, Enter.");
                yield break;
            }
            manager.StartSubsystems();
            ownsSession = true;
        }

        void OnDestroy()
        {
            if (!ownsSession || manager == null) return;
            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }

        /// <summary>Puts the learner's feet at 'feet' looking along 'yaw' (degrees), in XR and on desktop.</summary>
        public void PlaceAt(Vector3 feet, float yaw)
        {
            var forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            if (IsXR && origin != null)
            {
                origin.MatchOriginUpCameraForward(Vector3.up, forward);
                var head = origin.Camera.transform.position;
                origin.MoveCameraToWorldLocation(new Vector3(feet.x, head.y, feet.z));
            }
            else
            {
                transform.SetPositionAndRotation(new Vector3(feet.x, 0f, feet.z), Quaternion.Euler(0f, yaw, 0f));
                var desktop = GetComponent<DesktopFallbackRig>();
                if (desktop != null) desktop.ResetLook(yaw);
            }
        }

        /// <summary>Gentle controller buzz on both hands (no-op on desktop).</summary>
        public static void Haptic(float amplitude, float seconds)
        {
            if (!IsXR) return;
            foreach (var node in new[] { XRNode.LeftHand, XRNode.RightHand })
            {
                var device = InputDevices.GetDeviceAtXRNode(node);
                if (device.isValid && device.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse)
                    device.SendHapticImpulse(0u, amplitude, seconds);
            }
        }

        public static void Haptic(XRNode node, float amplitude, float seconds)
        {
            if (!IsXR) return;
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (device.isValid) device.SendHapticImpulse(0u, amplitude, seconds);
        }
    }
}
