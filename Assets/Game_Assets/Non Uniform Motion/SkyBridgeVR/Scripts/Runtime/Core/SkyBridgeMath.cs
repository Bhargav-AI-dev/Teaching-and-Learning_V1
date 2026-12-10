using System;
using System.Collections.Generic;
using System.Globalization;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Pure arithmetic of the lesson: d = v × t per interval, cumulative positions, average speed, the numeric entry
    /// parser and the answer comparison. Doubles throughout so 0.6 × 5 is exactly 3 for display and comparison.
    /// </summary>
    public static class SkyBridgeMath
    {
        public const double DefaultTolerance = 0.01;
        public const int DefaultMaxEntryChars = 6;

        public static double Distance(double averageSpeed, double duration) => averageSpeed * duration;

        public static double AverageSpeed(double distance, double duration) => duration > 0 ? distance / duration : 0;

        /// <summary>End position of each interval: x[i+1] = x[i] + d[i], starting at 0.</summary>
        public static double[] CumulativeEnds(IList<double> lengths)
        {
            var ends = new double[lengths.Count];
            double x = 0;
            for (int i = 0; i < lengths.Count; i++) { x += lengths[i]; ends[i] = x; }
            return ends;
        }

        public static double Sum(IList<double> values)
        {
            double s = 0;
            for (int i = 0; i < values.Count; i++) s += values[i];
            return s;
        }

        /// <summary>
        /// Reads a keypad entry: digits with at most one decimal separator ('.' or ','), positive and finite.
        /// Blank or malformed text returns false (it never costs a life).
        /// </summary>
        public static bool TryParseDistance(string text, out double value, int maxChars = DefaultMaxEntryChars)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string s = text.Trim().Replace(',', '.');
            if (s.Length > maxChars) return false;
            int dots = 0, digits = 0;
            foreach (char c in s)
            {
                if (c == '.') dots++;
                else if (c >= '0' && c <= '9') digits++;
                else return false;
            }
            if (dots > 1 || digits == 0) return false;
            if (!double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)) return false;
            return !double.IsNaN(value) && !double.IsInfinity(value) && value > 0;
        }

        public static bool Matches(double entered, double required, double tolerance = DefaultTolerance)
        {
            return Math.Abs(entered - required) <= tolerance + 1e-9;
        }

        public static bool NearlyEqual(double a, double b, double eps = 1e-6) => Math.Abs(a - b) <= eps;

        /// <summary>Short invariant number: 3, 2.5, 0.6, 1.25.</summary>
        public static string Format(double v)
        {
            return Math.Round(v, 2).ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
