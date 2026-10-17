using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Pure velocity maths shared by trains, objectives, UI and tests. All values in metres and seconds.</summary>
    public static class VelocityKinematics
    {
        public const float Epsilon = 1e-5f;

        public static int NormalizeSign(int sign) { return sign < 0 ? -1 : 1; }

        public static float SignedVelocity(float speedMagnitude, int directionSign)
        {
            return Mathf.Max(0f, speedMagnitude) * NormalizeSign(directionSign);
        }

        public static Vector3 WorldVelocity(Vector3 positiveDirection, float signedVelocity)
        {
            return positiveDirection.sqrMagnitude < Epsilon ? Vector3.zero : positiveDirection.normalized * signedVelocity;
        }

        /// <summary>Rate of change of |xB - xA| on one measured axis, from the actual signed velocities.</summary>
        public static float SeparationRate(float positionA, float velocityA, float positionB, float velocityB)
        {
            float separation = positionB - positionA;
            float relative = velocityB - velocityA;
            if (separation > Epsilon) return relative;
            if (separation < -Epsilon) return -relative;
            return Mathf.Abs(relative);
        }

        /// <summary>How fast the gap shrinks (positive = closing) on one axis.</summary>
        public static float ClosingSpeed(float positionA, float velocityA, float positionB, float velocityB)
        {
            return -SeparationRate(positionA, velocityA, positionB, velocityB);
        }

        /// <summary>Two trains approaching each other: the gap closes at the sum of the magnitudes.</summary>
        public static float OppositeDirectionClosingSpeed(float speedA, float speedB)
        {
            return Mathf.Abs(speedA) + Mathf.Abs(speedB);
        }

        /// <summary>Constant-deceleration stopping distance v^2/(2a); infinite when a is not positive.</summary>
        public static float BrakingDistance(float speed, float deceleration)
        {
            if (deceleration <= Epsilon) return float.PositiveInfinity;
            return speed * speed / (2f * deceleration);
        }

        public static float AverageVelocity(float displacement, float elapsed)
        {
            return elapsed <= Epsilon ? 0f : displacement / elapsed;
        }

        public static float AverageSpeed(float distanceTravelled, float elapsed)
        {
            return elapsed <= Epsilon ? 0f : Mathf.Abs(distanceTravelled) / elapsed;
        }

        public static Vector3 RelativeVelocity(Vector3 velocityA, Vector3 velocityB) { return velocityB - velocityA; }

        public static bool SameVelocity(Vector3 a, Vector3 b, float tolerance = 1e-3f)
        {
            return (a - b).sqrMagnitude <= tolerance * tolerance;
        }

        public static float MoveToward(float current, float target, float maxDelta)
        {
            if (Mathf.Abs(target - current) <= maxDelta + 1e-5f) return target;
            return current + Mathf.Sign(target - current) * maxDelta;
        }

        /// <summary>Compass word for a world direction on the ground plane (z = north, x = east).</summary>
        public static string CompassWord(Vector3 worldDirection)
        {
            if (worldDirection.sqrMagnitude < Epsilon) return "at rest";
            if (Mathf.Abs(worldDirection.x) >= Mathf.Abs(worldDirection.z)) return worldDirection.x >= 0f ? "east" : "west";
            return worldDirection.z >= 0f ? "north" : "south";
        }
    }
}