using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.InputSystem.XR.Haptics;
using UnityEngine.XR;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Short, optional controller pulses on both hands. Uses the XR input device API (supported by OpenXR on
    /// Quest Touch controllers), then the Input System command as a fallback. Silently does nothing without a
    /// haptic-capable controller or when haptics are switched off.</summary>
    public sealed class SkyBridgeHaptics : MonoBehaviour
    {
        public bool enabledByUser = true;
        [Range(0f, 1f)] public float intensity = 0.6f;

        public void Pulse(float amplitude, float seconds)
        {
            if (!enabledByUser || intensity <= 0f) return;
            float a = Mathf.Clamp01(amplitude * intensity);
            if (!Send(XRNode.LeftHand, a, seconds)) Send(XRController.leftHand, a, seconds);
            if (!Send(XRNode.RightHand, a, seconds)) Send(XRController.rightHand, a, seconds);
        }

        static bool Send(XRNode node, float amplitude, float seconds)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (!device.isValid) return false;
            if (!device.TryGetHapticCapabilities(out var caps) || !caps.supportsImpulse) return false;
            return device.SendHapticImpulse(0, amplitude, seconds);
        }

        static void Send(XRController device, float amplitude, float seconds)
        {
            if (device == null) return;
            try
            {
                var command = SendHapticImpulseCommand.Create(0, amplitude, seconds);
                device.ExecuteCommand(ref command);
            }
            catch (System.Exception) { /* no haptics on this device */ }
        }
    }
}
