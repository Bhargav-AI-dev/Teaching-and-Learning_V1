using System;
using System.Globalization;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Compass directions. None is the only valid direction for zero displacement.</summary>
    public enum NSDirection
    {
        None = 0,
        East = 1,
        North = 2,
        West = 3,
        South = 4
    }

    /// <summary>
    /// Formatting and classification of displacement vectors. COMPASS CONVENTION (lesson v8): the first side of the track,
    /// START (0 m) -> window 20, runs WEST, so world +X is West and world +Z is South (the compass is turned 180 degrees;
    /// the track itself did not move). Window 40, the far corner at (20, 20), is therefore South-West of START.
    /// </summary>
    public static class NSDirectionUtil
    {
        public const double ZeroTolerance = 0.05;

        public static double Magnitude(double dx, double dz) { return Math.Sqrt(dx * dx + dz * dz); }

        /// <summary>Axis direction of a displacement, or None when it is zero (within tolerance) or diagonal.</summary>
        public static NSDirection AxisDirection(double dx, double dz, double tolerance = ZeroTolerance)
        {
            if (Magnitude(dx, dz) <= tolerance) return NSDirection.None;
            if (Math.Abs(dz) <= tolerance) return dx > 0 ? NSDirection.West : NSDirection.East;
            if (Math.Abs(dx) <= tolerance) return dz > 0 ? NSDirection.South : NSDirection.North;
            return NSDirection.None;
        }

        public static bool IsDiagonal(double dx, double dz, double tolerance = ZeroTolerance)
        {
            return Math.Abs(dx) > tolerance && Math.Abs(dz) > tolerance;
        }

        public static string Name(NSDirection d)
        {
            switch (d)
            {
                case NSDirection.East: return "East";
                case NSDirection.North: return "North";
                case NSDirection.West: return "West";
                case NSDirection.South: return "South";
                default: return "none";
            }
        }

        /// <summary>Compass word for any non-zero vector: "West", "South", "South-West" ... (empty for zero).</summary>
        public static string CompassWord(double dx, double dz, double tolerance = ZeroTolerance)
        {
            if (Magnitude(dx, dz) <= tolerance) return "";
            string ns = Math.Abs(dz) > tolerance ? (dz > 0 ? "South" : "North") : "";
            string ew = Math.Abs(dx) > tolerance ? (dx > 0 ? "West" : "East") : "";
            return ns.Length > 0 && ew.Length > 0 ? ns + "-" + ew : ns + ew;
        }

        public static string Metres(double value, string format = "0.#")
        {
            if (Math.Abs(value) < 0.0005) value = 0.0;
            return value.ToString(format, CultureInfo.InvariantCulture) + " m";
        }

        /// <summary>"0 m", "10 m West", "28.3 m South-West".</summary>
        public static string Describe(double dx, double dz, double tolerance = ZeroTolerance)
        {
            double m = Magnitude(dx, dz);
            if (m <= tolerance) return "0 m";
            return Metres(m) + " " + CompassWord(dx, dz, tolerance);
        }
    }
}
