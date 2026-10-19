using System;
using System.Globalization;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Invariant-culture parsing of keypad input and tolerance-based scoring on raw numbers (rounding is display-only).</summary>
    public static class EomAnswerEvaluator
    {
        /// <summary>Parses a signed decimal such as "-2.5", "0" or ".5". Blank, malformed, NaN and infinity are rejected with a reason.</summary>
        public static bool TryParse(string text, out double value, out string error)
        {
            value = double.NaN; error = null;
            if (string.IsNullOrWhiteSpace(text)) { error = "Enter a number first."; return false; }
            string s = text.Trim().Replace('\u2212', '-');
            int digits = 0, dots = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= '0' && c <= '9') digits++;
                else if (c == '.') dots++;
                else if ((c == '-' || c == '+') && i == 0) { }
                else { error = "That is not a number."; return false; }
            }
            if (digits == 0 || dots > 1) { error = "That is not a number."; return false; }
            if (!double.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)) { error = "That is not a number."; return false; }
            if (double.IsNaN(value) || double.IsInfinity(value)) { error = "That number is not finite."; value = double.NaN; return false; }
            return true;
        }

        public static double Tolerance(double expected, double absolute, double relative)
        {
            return Math.Max(absolute, relative * Math.Abs(expected));
        }

        public static bool IsCorrect(double value, double expected, double absolute, double relative)
        {
            if (!EomKinematicsMath.IsFinite(value) || !EomKinematicsMath.IsFinite(expected)) return false;
            return Math.Abs(value - expected) <= Tolerance(expected, absolute, relative) + 1e-12;
        }

        /// <summary>Display formatting only (up to two decimals, invariant, true minus sign).</summary>
        public static string Format(double v)
        {
            if (Math.Abs(v) < 0.005) v = 0;
            string s = v.ToString("0.##", CultureInfo.InvariantCulture);
            return s.StartsWith("-") ? "\u2212" + s.Substring(1) : s;
        }
    }
}