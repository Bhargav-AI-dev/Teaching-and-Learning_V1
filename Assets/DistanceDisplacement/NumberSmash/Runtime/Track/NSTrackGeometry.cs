using System;
using System.Collections.Generic;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Pure coordinate mapping for the closed square track (1 Unity unit = 1 m, X east, Z north, Y up).
    /// Everything derives from <see cref="StationSpacing"/> and <see cref="StationCount"/>: 16 windows, 4 per side, 5 m
    /// apart, so the square is 20 m x 20 m and the perimeter is 80 m. Each window is LABELLED with its position in metres
    /// along the track from START (<see cref="Label"/>): 0, 5, 10 ... 75; corners 0 (0,0), 20 (20,0), 40 (20,20), 60 (0,20).
    /// The journey coordinate u is measured in METRES along the perimeter (unwrapped: it may leave [0, Perimeter)).
    /// Internally a station is identified by its index 0..15; players only ever see labels.
    /// </summary>
    public static class NSTrackGeometry
    {
        /// <summary>The single size constant: metres between adjacent stations.</summary>
        public const double StationSpacing = 5.0;
        public const int StationCount = 16;
        public const int StationsPerSide = 4;
        public const double SideLength = StationSpacing * StationsPerSide;      // 20 m
        public const double Perimeter = StationSpacing * StationCount;          // 80 m
        public const double CentreX = SideLength * 0.5;
        public const double CentreZ = SideLength * 0.5;

        /// <summary>Half width of the walkable lane around the centreline (3 m walkway).</summary>
        public const float LaneHalfWidth = 1.5f;
        /// <summary>Horizontal offset of each window from its centreline anchor toward the outside of the square.</summary>
        public const float GlassOutwardOffset = 0.75f;

        /// <summary>The number painted on a station's window and floor: its position in metres along the track from START.</summary>
        public static int Label(int stationId) { return (int)Math.Round(StationU(stationId)); }

        /// <summary>The station whose label is the given number of metres, or -1.</summary>
        public static int StationForLabel(int labelMetres)
        {
            for (int i = 0; i < StationCount; i++) if (Label(i) == labelMetres) return i;
            return -1;
        }

        /// <summary>Perimeter coordinate (m) of a station's measurement anchor.</summary>
        public static double StationU(int stationId) { return stationId * StationSpacing; }

        /// <summary>Nearest station to a (possibly unwrapped) coordinate.</summary>
        public static int StationAt(double u)
        {
            return (int)Math.Round(Wrap(u) / StationSpacing) % StationCount;
        }

        /// <summary>Wraps an unwrapped perimeter coordinate to [0, Perimeter).</summary>
        public static double Wrap(double u)
        {
            if (double.IsNaN(u) || double.IsInfinity(u)) return 0.0;
            double s = u % Perimeter;
            if (s < 0.0) s += Perimeter;
            if (s >= Perimeter) s = 0.0;
            return s;
        }

        /// <summary>Plan section 4.2 formula, scaled by the side length, in double precision.</summary>
        public static void PointXZ(double u, out double x, out double z)
        {
            double s = Wrap(u);
            double L = SideLength;
            if (s <= L) { x = s; z = 0.0; }
            else if (s <= 2 * L) { x = L; z = s - L; }
            else if (s <= 3 * L) { x = 3 * L - s; z = L; }
            else { x = 0.0; z = 4 * L - s; }
        }

        public static Vector2 PointXZ(double u)
        {
            PointXZ(u, out double x, out double z);
            return new Vector2((float)x, (float)z);
        }

        /// <summary>World position on the centreline at floor height.</summary>
        public static Vector3 TrackPoint(double u, float floorY = 0f)
        {
            PointXZ(u, out double x, out double z);
            return new Vector3((float)x, floorY, (float)z);
        }

        public static Vector3 StationPosition(int stationId, float floorY = 0f)
        {
            return TrackPoint(StationU(stationId), floorY);
        }

        public static bool IsValidStation(int stationId) { return stationId >= 0 && stationId < StationCount; }

        public static bool IsCorner(int stationId) { return stationId % StationsPerSide == 0; }

        /// <summary>Side index 0 (south, +X), 1 (east, +Z), 2 (north, -X), 3 (west, -Z) containing u.</summary>
        public static int SideIndex(double u)
        {
            double s = Wrap(u);
            int side = (int)Math.Floor(s / SideLength);
            return Mathf.Clamp(side, 0, 3);
        }

        /// <summary>Side a station's window belongs to (corner stations start a side: labels 0, 20, 40, 60).</summary>
        public static int StationSide(int stationId) { return Mathf.Clamp(stationId / StationsPerSide, 0, 3); }

        static Vector3 SideTangent(int side)
        {
            switch (side)
            {
                case 0: return Vector3.right;
                case 1: return Vector3.forward;
                case 2: return Vector3.left;
                default: return Vector3.back;
            }
        }

        /// <summary>Outward horizontal normal of a side (away from the square's centre).</summary>
        public static Vector3 SideOutward(int side)
        {
            switch (side)
            {
                case 0: return Vector3.back;
                case 1: return Vector3.right;
                case 2: return Vector3.forward;
                default: return Vector3.left;
            }
        }

        /// <summary>Unit travel direction at u when moving with sign dir (+1 increasing, -1 decreasing). Corners use the side being entered.</summary>
        public static Vector3 TravelDirection(double u, int dir)
        {
            if (dir == 0) dir = 1;
            int side = SideIndex(u + dir * 1e-4);
            return SideTangent(side) * dir;
        }

        /// <summary>Outward normal at an arbitrary u (corner points use the outward angle bisector).</summary>
        public static Vector3 OutwardAt(double u)
        {
            double s = Wrap(u);
            double r = s % SideLength;
            if (r < 1e-6 || SideLength - r < 1e-6)
            {
                int corner = (int)Math.Round(s / SideLength) % 4;
                int before = (corner + 3) % 4;
                return (SideOutward(before) + SideOutward(corner)).normalized;
            }
            return SideOutward(SideIndex(s));
        }

        /// <summary>Outward direction used to place and face a station's window (corner = outward bisector).</summary>
        public static Vector3 StationOutward(int stationId)
        {
            return OutwardAt(StationU(stationId));
        }

        /// <summary>Window centre for a station: anchor + outward offset + height.</summary>
        public static Vector3 GlassPosition(int stationId, float height, float floorY = 0f, float outwardOffset = GlassOutwardOffset)
        {
            return StationPosition(stationId, floorY) + StationOutward(stationId) * outwardOffset + Vector3.up * height;
        }

        /// <summary>Rotation of a window: its +Z (forward) points outward, so its readable face (-Z side) faces the standing station.</summary>
        public static Quaternion GlassRotation(int stationId)
        {
            return Quaternion.LookRotation(StationOutward(stationId), Vector3.up);
        }

        /// <summary>Shortest loop-aware distance (m) along the track between two perimeter coordinates (handles 19/0).</summary>
        public static double LoopDistance(double a, double b)
        {
            double d = Math.Abs(Wrap(a) - Wrap(b));
            return Math.Min(d, Perimeter - d);
        }

        /// <summary>Loop-aware distance (m) from a coordinate to a station's anchor.</summary>
        public static double DistanceToStation(double u, int stationId)
        {
            return LoopDistance(u, StationU(stationId));
        }

        /// <summary>Corner coordinates (multiples of the side length, unwrapped) strictly between a and b, in travel order.</summary>
        public static void CornersBetween(double a, double b, List<double> result)
        {
            result.Clear();
            if (Math.Abs(b - a) < 1e-9) return;
            if (b > a)
            {
                double c = (Math.Floor(a / SideLength + 1e-9) + 1.0) * SideLength;
                for (; c < b - 1e-9; c += SideLength) result.Add(c);
            }
            else
            {
                double c = (Math.Ceiling(a / SideLength - 1e-9) - 1.0) * SideLength;
                for (; c > b + 1e-9; c -= SideLength) result.Add(c);
            }
        }

        /// <summary>Points along the centreline from a to b (inclusive) with every corner in between.</summary>
        public static void PathPoints(double a, double b, float y, List<Vector3> points, List<double> scratch)
        {
            points.Clear();
            points.Add(TrackPoint(a, y));
            CornersBetween(a, b, scratch);
            for (int i = 0; i < scratch.Count; i++) points.Add(TrackPoint(scratch[i], y));
            points.Add(TrackPoint(b, y));
        }
    }
}
