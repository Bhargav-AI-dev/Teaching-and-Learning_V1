using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Average-acceleration answers and their common-mistake distractors, computed from recorded values.</summary>
    public static class NumAnswerEvaluator
    {
        public const float AnswerTolerance = 0.051f;

        /// <summary>Rounds a value the way it is shown to the learner (1 decimal for speed and time).</summary>
        public static float Shown(float value) { return Mathf.Round(value * 10f) / 10f; }

        /// <summary>a = (v_final - v_initial) / elapsed, using the displayed (rounded) values so the learner can
        /// reproduce it exactly. Returns false when elapsed time is zero (no question may be created).</summary>
        public static bool TryAverageAcceleration(float vInitial, float vFinal, float elapsed, out float acceleration)
        {
            return NumLongitudinalMotionModel.TryAverageAcceleration(Shown(vInitial), Shown(vFinal), Shown(elapsed), out acceleration);
        }

        public static string FormatAcceleration(float a) { return a.ToString("0.00") + " m/s\u00B2"; }
        public static string FormatSpeed(float v) { return v.ToString("0.0") + " m/s"; }

        /// <summary>Builds the acceleration question choices: correct + distractors from typical mistakes
        /// (reversed subtraction, speed divided by time, no division by time). Null when elapsed time is zero.</summary>
        public static List<NumAnswerChoice> AccelerationChoices(float vInitial, float vFinal, float elapsed, int count)
        {
            if (!TryAverageAcceleration(vInitial, vFinal, elapsed, out float a)) return null;
            float v1 = Shown(vInitial), v2 = Shown(vFinal), t = Shown(elapsed);
            var list = new List<NumAnswerChoice> { new NumAnswerChoice(FormatAcceleration(a), true, "") };
            var candidates = new List<(float value, string why)>
            {
                ((v1 - v2) / t, "That reverses the subtraction. Use final speed minus initial speed: the speed went UP, so the acceleration is positive."),
                (v2 / t, "That divides a speed by the time. Average acceleration uses the CHANGE in speed (v\u2082 \u2212 v\u2081) divided by elapsed time."),
                (v2 - v1, "That is the change in speed only. Divide the change in speed by the elapsed time to get m/s\u00B2."),
                ((v2 - v1) / (2f * t), "Check the elapsed time: use the time between the two gate samples."),
                ((v2 + v1) / t, "Adding the speeds is not a change in speed. Subtract: final speed minus initial speed.")
            };
            foreach (var c in candidates)
            {
                if (list.Count >= Mathf.Max(2, count)) break;
                string text = FormatAcceleration(c.value);
                bool dup = false;
                foreach (var e in list) if (e.text == text) dup = true;
                if (!dup) list.Add(new NumAnswerChoice(text, false, c.why));
            }
            return list;
        }

        public static bool IsCorrectAcceleration(float answer, float vInitial, float vFinal, float elapsed)
        {
            return TryAverageAcceleration(vInitial, vFinal, elapsed, out float a) && Mathf.Abs(answer - a) <= AnswerTolerance;
        }
    }
}