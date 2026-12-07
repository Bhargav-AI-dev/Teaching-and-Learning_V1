using System;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Allowed guided movement for the current mission step: the unwrapped coordinate u may move only inside [Min, Max]
    /// and only in Direction (+1 increasing, -1 decreasing, 0 either way). Locked means no movement at all.
    /// </summary>
    public readonly struct NSMoveConstraint
    {
        public readonly double Min;
        public readonly double Max;
        public readonly int Direction;
        public readonly bool IsLocked;
        /// <summary>Free roaming: movement stops at every station anchor (push the stick again to go on).</summary>
        public readonly bool StopAtStations;

        public NSMoveConstraint(double min, double max, int direction, bool stopAtStations = false)
        {
            Min = Math.Min(min, max);
            Max = Math.Max(min, max);
            Direction = Math.Sign(direction);
            IsLocked = false;
            StopAtStations = stopAtStations;
        }

        NSMoveConstraint(bool locked)
        {
            Min = 0; Max = 0; Direction = 0; IsLocked = locked; StopAtStations = false;
        }

        /// <summary>Free choice of route in both directions, stopping at every window (free-route challenges).</summary>
        public static NSMoveConstraint Free { get { return new NSMoveConstraint(-1e6, 1e6, 0, true); } }

        public static NSMoveConstraint Locked { get { return new NSMoveConstraint(true); } }

        /// <summary>Movement from one anchor to the next, in that direction only.</summary>
        public static NSMoveConstraint Toward(double from, double anchor)
        {
            if (Math.Abs(anchor - from) < 1e-9) return Locked;
            return anchor > from ? new NSMoveConstraint(from, anchor, 1) : new NSMoveConstraint(anchor, from, -1);
        }
    }

    /// <summary>Pure locomotion step used by the headset rig and by automated tests alike.</summary>
    public static class NSLocomotionMath
    {
        /// <summary>The next station anchor strictly beyond u in direction dir (unwrapped metres).</summary>
        public static double NextStation(double u, int dir)
        {
            double sp = NSTrackGeometry.StationSpacing;
            return dir > 0 ? (Math.Floor(u / sp + 1e-9) + 1.0) * sp : (Math.Ceiling(u / sp - 1e-9) - 1.0) * sp;
        }

        /// <summary>True when u sits exactly on a station anchor.</summary>
        public static bool AtStation(double u)
        {
            double sp = NSTrackGeometry.StationSpacing;
            return Math.Abs(u / sp - Math.Round(u / sp)) * sp < 1e-6;
        }

        public const float DeadZone = 0.2f;

        /// <summary>Applies the stick dead zone and rescales the remainder to [-1, 1].</summary>
        public static float ShapeStick(float stick)
        {
            if (float.IsNaN(stick) || float.IsInfinity(stick)) return 0f;
            float a = Math.Abs(stick);
            if (a < DeadZone) return 0f;
            float shaped = Math.Min(1f, (a - DeadZone) / (1f - DeadZone));
            return Math.Sign(stick) * shaped;
        }

        /// <summary>
        /// Accepted change of u for one frame. Zero when movement is not allowed (modal, pause, fade, reset) or blocked.
        /// With followGuide, pushing the stick forward moves along the step's required direction; otherwise forward is increasing u.
        /// The result never jumps: it is always in the stick's direction and no larger than the requested step.
        /// </summary>
        public static double ComputeDelta(double u, float stick, float deltaTime, float speed, NSMoveConstraint c, bool canMove, bool followGuide)
        {
            if (!canMove || c.IsLocked || deltaTime <= 0f || speed <= 0f) return 0.0;
            float shaped = ShapeStick(stick);
            if (shaped == 0f) return 0.0;
            int sign = Math.Sign(shaped);
            if (followGuide && c.Direction != 0) sign *= c.Direction;
            double request = sign * Math.Abs(shaped) * speed * deltaTime;
            if (c.Direction != 0 && Math.Sign(request) != c.Direction) return 0.0;
            double target = Math.Max(c.Min, Math.Min(c.Max, u + request));
            if (c.StopAtStations)
            {
                double stop = NextStation(u, Math.Sign(request));
                if (Math.Sign(request) > 0 ? target > stop : target < stop) target = stop;
            }
            double delta = target - u;
            if (Math.Abs(delta) < 1e-12) return 0.0;
            if (Math.Sign(delta) != Math.Sign(request)) return 0.0;
            if (Math.Abs(delta) > Math.Abs(request) + 1e-9) return 0.0;
            return delta;
        }
    }
}
