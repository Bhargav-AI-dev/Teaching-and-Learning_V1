// SpeedMath: pure speed / distance / time helpers used by the whole game (v = d / t).
// No UnityEngine references so it can be unit tested and reused by the validator.
using System;

namespace SpeedParcelSort
{
    public static class SpeedMath
    {
        /// <summary>The five belt speeds offered by the CONVEYOR SPEED bar, in m/s.</summary>
        public static readonly double[] Speeds = { 0.2, 0.4, 0.6, 0.8, 1.0 };

        public const double MarkerDistance = 2.0;    // A -> B, metres
        public const double GrabZoneLength = 2.10;   // z 0.30 .. 2.40
        public const double MinSpacing = 0.90;       // user decision (Phase 0): max(0.90 m, v x 1.5 s)
        public const double SpacingSeconds = 1.5;

        public static double TravelTime(double distance, double speed)
        {
            return speed <= 0 ? double.PositiveInfinity : distance / speed;
        }

        public static double SpeedFrom(double distance, double time)
        {
            return time <= 0 ? 0 : distance / time;
        }

        public static double CatchWindow(double zoneLength, double speed)
        {
            return TravelTime(zoneLength, speed);
        }

        public static double Spacing(double speed)
        {
            return Math.Max(MinSpacing, speed * SpacingSeconds);
        }

        public static double SpawnInterval(double speed)
        {
            return speed <= 0 ? double.PositiveInfinity : Spacing(speed) / speed;
        }

        public static double CmToM(double cm) { return cm / 100.0; }

        public static double Round2(double x) { return Math.Round(x, 2, MidpointRounding.AwayFromZero); }

        /// <summary>Index of the offered speed closest to v (0..4).</summary>
        public static int SpeedIndex(double v)
        {
            int best = 0; double bestD = double.MaxValue;
            for (int i = 0; i < Speeds.Length; i++)
            {
                double d = Math.Abs(Speeds[i] - v);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        public static bool IsOfferedSpeed(double v)
        {
            return Math.Abs(Speeds[SpeedIndex(v)] - v) < 1e-6;
        }

        public static string Mps(double v) { return v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); }
        public static string Sec(double t) { return t.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); }
        public static string Metres(double d) { return d.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); }
    }
}