// HapticsService: routes haptic pulses (section 9.4) to the active IHandInput. On desktop the glove shakes instead.
using System.Collections;
using UnityEngine;

namespace SpeedParcelSort
{
    public static class HapticsService
    {
        public static IHandInput input;

        public const float GrabAmp = 0.15f, GrabDur = 0.05f;
        public const float ButtonAmp = 0.25f, ButtonDur = 0.04f;
        public const float CorrectAmp = 0.45f, CorrectDur = 0.10f;
        public const float WrongAmp = 0.8f, WrongDur = 0.12f;
        public const float MissedAmp = 0.3f, MissedDur = 0.08f;

        public static void Pulse(int hand, float amplitude, float duration)
        {
            if (input == null || hand < 0) return;
            input.Haptic(hand, amplitude, duration);
        }

        public static void Both(float amplitude, float duration) { Pulse(0, amplitude, duration); Pulse(1, amplitude, duration); }

        public static void Double(MonoBehaviour host, int hand, float amplitude, float duration)
        {
            if (host == null || !host.isActiveAndEnabled) { Pulse(hand, amplitude, duration); return; }
            host.StartCoroutine(DoubleRoutine(hand, amplitude, duration));
        }

        static IEnumerator DoubleRoutine(int hand, float a, float d)
        {
            Pulse(hand, a, d);
            yield return new WaitForSeconds(d + 0.08f);
            Pulse(hand, a, d);
        }
    }
}