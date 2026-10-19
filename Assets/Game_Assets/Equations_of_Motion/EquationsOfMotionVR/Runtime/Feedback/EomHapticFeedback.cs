using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.InputSystem.XR.Haptics;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Short controller pulses (optional, reduced amplitude when reduced effects is on).</summary>
    public sealed class EomHapticFeedback : MonoBehaviour
    {
        public EomComfortSettings comfort;
        public int PulsesSent { get; private set; }

        public void Pulse(int slot, float amplitude, float duration)
        {
            if (slot < 0 || slot > 1) return;
            if (comfort != null && !comfort.haptics) return;
            if (comfort != null && comfort.reducedEffects) amplitude *= 0.5f;
            InputDevice device = slot == 0 ? (InputDevice)XRController.leftHand : XRController.rightHand;
            if (device == null) return;
            var cmd = SendHapticImpulseCommand.Create(0, Mathf.Clamp01(amplitude), Mathf.Max(0.01f, duration));
            device.ExecuteCommand(ref cmd);
            PulsesSent++;
        }
    }
}