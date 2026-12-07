using UnityEngine;
using UnityEngine.XR;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Short, low-intensity pulses on the striking controller only. Can be disabled in comfort options.</summary>
    public sealed class NSHapticFeedback : MonoBehaviour
    {
        public bool hapticsEnabled = true;
        [Range(0f, 1f)] public float smashAmplitude = 0.45f;
        public float smashDuration = 0.08f;
        [Range(0f, 1f)] public float wrongAmplitude = 0.2f;
        public float wrongDuration = 0.05f;

        public void Smash(NSControllerStrikeSensor sensor) { Pulse(sensor, smashAmplitude, smashDuration); }

        /// <summary>Strong, short pulse on the punching controller only, scaled with punch power (1..2).</summary>
        public void Punch(NSControllerStrikeSensor sensor, float power)
        {
            float k = Mathf.Clamp01((power - 1f));
            Pulse(sensor, Mathf.Lerp(0.7f, 1f, k), Mathf.Lerp(0.09f, 0.16f, k));
        }
        public void Wrong(NSControllerStrikeSensor sensor) { Pulse(sensor, wrongAmplitude, wrongDuration); }

        public void Pulse(NSControllerStrikeSensor sensor, float amplitude, float duration)
        {
            if (!hapticsEnabled || sensor == null) return;
            var player = sensor.hapticPlayer;
            if (player != null && player.isActiveAndEnabled && player.SendHapticImpulse(amplitude, duration)) return;
            var device = InputDevices.GetDeviceAtXRNode(sensor.isLeft ? XRNode.LeftHand : XRNode.RightHand);
            if (device.isValid) device.SendHapticImpulse(0u, amplitude, duration);
        }
    }
}
