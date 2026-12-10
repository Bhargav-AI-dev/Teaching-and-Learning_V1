using System;
using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// The three length choices for a missing link: the correct d = v × t and two distractors built from typical
    /// mistakes: adding instead of multiplying (v + t), dividing (t ÷ v), and the factor-of-two slips (2d, d/2).
    /// The addition mistake is always offered when it is usable, so the choice genuinely tests the formula. All values
    /// are positive, distinct (by at least 0.25 m) and rounded to 2 decimals; the order is shuffled.
    /// </summary>
    public static class SkyBridgeChoiceGenerator
    {
        public const int Count = 3;
        const double MinGap = 0.25;

        public static double[] Make(SkyBridgeSegmentData segment, Random random, out int correctIndex)
        {
            double correct = Round(segment.length);
            double v = segment.speed, t = segment.duration;
            var picked = new List<double> { correct };
            TryAdd(picked, v + t);
            var others = new List<double> { correct * 2, correct / 2, t / v, correct + t, Math.Max(0.5, correct - t * 0.5) };
            while (picked.Count < Count && others.Count > 0)
            {
                int k = random.Next(others.Count);
                TryAdd(picked, others[k]);
                others.RemoveAt(k);
            }
            for (double step = 1; picked.Count < Count; step++) TryAdd(picked, correct + step * (picked.Count % 2 == 0 ? -1.5 : 1.5));
            for (int i = picked.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (picked[i], picked[j]) = (picked[j], picked[i]);
            }
            correctIndex = picked.IndexOf(correct);
            return picked.ToArray();
        }

        static void TryAdd(List<double> list, double value)
        {
            value = Round(value);
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0 || value > 200) return;
            foreach (var x in list) if (Math.Abs(x - value) < MinGap) return;
            list.Add(value);
        }

        static double Round(double v) => Math.Round(v, 2);
    }
}
