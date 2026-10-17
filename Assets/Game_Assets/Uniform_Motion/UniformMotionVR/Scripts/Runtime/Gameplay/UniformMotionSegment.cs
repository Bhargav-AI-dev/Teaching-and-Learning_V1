using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Immutable uniform rectilinear motion p(t) = p0 + v (t - t0). Before t0 the body rests at p0.
    /// After the planned duration the motion simply continues at the same velocity (no easing, no stop).</summary>
    public readonly struct UniformMotionSegment
    {
        public readonly Vector3 Origin;
        public readonly Vector3 Velocity;
        public readonly float StartTime;
        public readonly float Duration;

        public UniformMotionSegment(Vector3 origin, Vector3 velocity, float startTime, float duration)
        {
            Origin = origin;
            Velocity = velocity;
            StartTime = startTime;
            Duration = Mathf.Max(0f, duration);
        }

        public static UniformMotionSegment Between(Vector3 from, Vector3 to, float startTime, float duration)
        {
            Vector3 v = duration > UniformMotionMath.Epsilon ? (to - from) / duration : Vector3.zero;
            return new UniformMotionSegment(from, v, startTime, duration);
        }

        public float Speed => Velocity.magnitude;
        public float EndTime => StartTime + Duration;
        public Vector3 End => Origin + Velocity * Duration;
        public float Elapsed(float time) { return Mathf.Max(0f, time - StartTime); }
        public Vector3 Evaluate(float time) { return Origin + Velocity * Elapsed(time); }
        public bool IsFinished(float time) { return time >= EndTime - 1e-6f; }
    }
}