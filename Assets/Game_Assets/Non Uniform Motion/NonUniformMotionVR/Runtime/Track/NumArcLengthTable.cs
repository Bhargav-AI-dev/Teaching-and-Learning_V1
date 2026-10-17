using System;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Maps spline parameter u to arc length s and back. Built by dense chord sampling; lookups are binary searches
    /// with linear interpolation, so equal steps in distance are equal steps along the rail (uniform steps in u are
    /// not, which is why the ride never advances in u directly).
    /// </summary>
    public sealed class NumArcLengthTable
    {
        readonly float[] u;
        readonly float[] s;

        public float Length { get; }
        public float MaxParameter { get; }
        public int Count => u.Length;

        /// <param name="positionAt">Curve position at parameter u (x, y, z).</param>
        /// <param name="maxParameter">Parameter range is [0, maxParameter].</param>
        /// <param name="samples">Number of chords (more = more accurate).</param>
        public NumArcLengthTable(Func<float, UnityEngine.Vector3> positionAt, float maxParameter, int samples)
        {
            if (positionAt == null) throw new ArgumentNullException(nameof(positionAt));
            if (maxParameter <= 0f) throw new ArgumentOutOfRangeException(nameof(maxParameter));
            samples = Math.Max(2, samples);
            MaxParameter = maxParameter;
            u = new float[samples + 1];
            s = new float[samples + 1];
            var prev = positionAt(0f);
            double total = 0;
            for (int i = 1; i <= samples; i++)
            {
                float ui = maxParameter * i / samples;
                var p = positionAt(ui);
                total += (p - prev).magnitude;
                u[i] = ui;
                s[i] = (float)total;
                prev = p;
            }
            Length = (float)total;
        }

        public float DistanceAtParameter(float param)
        {
            if (param <= 0f) return 0f;
            if (param >= MaxParameter) return Length;
            float f = param / MaxParameter * (u.Length - 1);
            int i = (int)f;
            float t = f - i;
            return s[i] + (s[i + 1] - s[i]) * t;
        }

        public float ParameterAtDistance(float distance)
        {
            if (distance <= 0f) return 0f;
            if (distance >= Length) return MaxParameter;
            int lo = 0, hi = s.Length - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (s[mid] <= distance) lo = mid; else hi = mid;
            }
            float span = s[hi] - s[lo];
            float t = span > 1e-6f ? (distance - s[lo]) / span : 0f;
            return u[lo] + (u[hi] - u[lo]) * t;
        }

        /// <summary>True when cumulative length never decreases (used by tests and validation).</summary>
        public bool IsMonotonic()
        {
            for (int i = 1; i < s.Length; i++) if (s[i] < s[i - 1]) return false;
            return true;
        }
    }
}