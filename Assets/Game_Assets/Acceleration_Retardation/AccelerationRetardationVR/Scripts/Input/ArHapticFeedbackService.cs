using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.InputSystem.XR.Haptics;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Short haptic ticks (detents, button presses, warnings). Scaled down when reduced haptics is enabled; silent without XR hardware.</summary>
    public sealed class ArHapticFeedbackService : MonoBehaviour
    {
        public ArAccessibilitySettings settings;
        [Range(0f, 1f)] public float reducedScale = 0.35f;

        public int PulseCount { get; private set; }
        public float LastAmplitude { get; private set; }

        /// <summary>Sends an impulse to a hand (0 = left, 1 = right).</summary>
        public void Pulse(int hand, float amplitude, float seconds)
        {
            if (settings != null && settings.reducedHaptics) { amplitude *= reducedScale; seconds *= 0.6f; }
            PulseCount++;
            LastAmplitude = amplitude;
            var device = hand == 0 ? XRController.leftHand : XRController.rightHand;
            if (device == null) return;
            try
            {
                var cmd = SendHapticImpulseCommand.Create(0, Mathf.Clamp01(amplitude), Mathf.Max(0.005f, seconds));
                device.ExecuteCommand(ref cmd);
            }
            catch (System.Exception) { /* haptics are optional */ }
        }

        public void Tick(int hand) { Pulse(hand, 0.25f, 0.02f); }
        public void Detent(int hand) { Pulse(hand, 0.45f, 0.03f); }
        public void Warning(int hand) { Pulse(hand, 0.3f, 0.08f); }
        public void Click(int hand) { Pulse(hand, 0.55f, 0.04f); }
    }
}
