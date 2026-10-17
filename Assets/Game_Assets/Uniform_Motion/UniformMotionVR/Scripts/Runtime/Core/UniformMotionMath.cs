using System;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>
    /// Pure uniform-motion relations used by every part of the game (motion, HUD, graph, evaluation):
    /// d = v t, x = x0 + v t, t = d / v and v = (p(T) - p0) / T. One Unity unit is one metre.
    /// </summary>
    public static class UniformMotionMath
    {
        public const float Epsilon = 1e-5f;

        static bool Finite(float f) { return !float.IsNaN(f) && !float.IsInfinity(f); }

        public static bool IsValidHorizon(float time) { return Finite(time) && time > Epsilon; }

        /// <summary>Signed displacement d = v t. Time must be zero or positive.</summary>
        public static float Displacement(float velocity, float time)
        {
            if (!Finite(velocity) || !Finite(time)) throw new ArgumentException("Velocity and time must be finite numbers.");
            if (time < 0f) throw new ArgumentOutOfRangeException(nameof(time), "Elapsed time cannot be negative.");
            return velocity * time;
        }

        /// <summary>Final position x = x0 + v t.</summary>
        public static float FuturePosition(float x0, float velocity, float time) { return x0 + Displacement(velocity, time); }

        public static Vector3 FuturePosition(Vector3 p0, Vector3 velocity, float time)
        {
            if (time < 0f) throw new ArgumentOutOfRangeException(nameof(time), "Elapsed time cannot be negative.");
            return p0 + velocity * time;
        }

        /// <summary>t = d / v. Returns false for a zero or negative speed, a negative distance or non-finite input.</summary>
        public static bool TryTravelTime(float distance, float speed, out float time)
        {
            time = 0f;
            if (!Finite(distance) || !Finite(speed) || distance < 0f || speed <= Epsilon) return false;
            time = distance / speed;
            return true;
        }

        public static float TravelTime(float distance, float speed)
        {
            if (!TryTravelTime(distance, speed, out float t)) throw new ArgumentOutOfRangeException(nameof(speed), "Travel time needs a non-negative distance and a speed greater than zero.");
            return t;
        }

        /// <summary>Average speed = distance / time (time must be positive).</summary>
        public static float Speed(float distance, float time)
        {
            if (!IsValidHorizon(time)) throw new ArgumentOutOfRangeException(nameof(time), "Time must be greater than zero.");
            return distance / time;
        }

        /// <summary>Constant velocity that carries a body from start to target in exactly the horizon T.</summary>
        public static bool TryRequiredVelocity(Vector3 target, Vector3 start, float horizon, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (!IsValidHorizon(horizon)) return false;
            velocity = (target - start) / horizon;
            return true;
        }

        public static float RequiredVelocity(float targetX, float startX, float horizon)
        {
            if (!IsValidHorizon(horizon)) throw new ArgumentOutOfRangeException(nameof(horizon), "The time horizon must be greater than zero.");
            return (targetX - startX) / horizon;
        }

        public static float SpatialError(float predicted, float actual) { return Mathf.Abs(predicted - actual); }

        public static float TemporalError(float observed, float expected) { return Mathf.Abs(observed - expected); }

        public static float SnapToStep(float value, float step)
        {
            if (step <= Epsilon) return value;
            return Mathf.Round(value / step) * step;
        }

        /// <summary>Formats a number the way the boards show it: whole numbers without decimals, otherwise up to two.</summary>
        public static string Format(float value)
        {
            float r = Mathf.Round(value);
            if (Mathf.Abs(value - r) < 0.005f) return r.ToString("0");
            float r1 = Mathf.Round(value * 10f) / 10f;
            if (Mathf.Abs(value - r1) < 0.005f) return r1.ToString("0.0");
            return value.ToString("0.00");
        }

        public static string FormatSigned(float value) { return value > 0f ? "+" + Format(value) : value < 0f ? "\u2212" + Format(-value) : "0"; }
    }
}