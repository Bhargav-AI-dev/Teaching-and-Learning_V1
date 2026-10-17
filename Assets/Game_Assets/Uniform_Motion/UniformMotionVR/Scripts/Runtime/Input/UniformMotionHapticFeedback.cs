using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Optional short haptic pulses (socket, marker, hit, warning, completion). Skipped when the learner turns
    /// haptics off or the active input has no haptic device; every pulse also has a visual equivalent.</summary>
    public sealed class UniformMotionHapticFeedback : MonoBehaviour
    {
        [SerializeField] internal UniformMotionInputRouter router;
        [SerializeField] internal float amplitude = 0.35f;

        UniformMotionGameEvents events;
        UniformMotionSessionProgress progress;

        public void Initialize(UniformMotionGameEvents gameEvents, UniformMotionSessionProgress sessionProgress, float amp)
        {
            if (events != null) events.HapticRequested -= OnHaptic;
            events = gameEvents;
            progress = sessionProgress;
            amplitude = amp;
            if (events != null) events.HapticRequested += OnHaptic;
        }

        void OnDestroy() { if (events != null) events.HapticRequested -= OnHaptic; }

        void OnHaptic(UniformHapticKind kind)
        {
            if (router == null || router.Active == null || (progress != null && !progress.hapticsEnabled)) return;
            float duration;
            float a = amplitude;
            switch (kind)
            {
                case UniformHapticKind.Socket: duration = 0.06f; break;
                case UniformHapticKind.Marker: duration = 0.04f; break;
                case UniformHapticKind.Hit: duration = 0.12f; a *= 1.4f; break;
                case UniformHapticKind.Warning: duration = 0.2f; a *= 1.2f; break;
                case UniformHapticKind.Complete: duration = 0.3f; break;
                default: duration = 0.03f; break;
            }
            router.Active.Pulse(kind, Mathf.Clamp01(a), duration);
        }
    }
}