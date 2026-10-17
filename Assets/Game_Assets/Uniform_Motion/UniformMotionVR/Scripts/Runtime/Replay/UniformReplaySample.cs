using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Logical-time evidence sample of one run.</summary>
    public readonly struct UniformReplaySample
    {
        public readonly float Time;
        public readonly Vector3 Ball;
        public readonly bool BallVisible;
        public readonly Vector3 Target;
        public readonly bool TargetVisible;

        public UniformReplaySample(float time, Vector3 ball, bool ballVisible, Vector3 target, bool targetVisible)
        {
            Time = time;
            Ball = ball;
            BallVisible = ballVisible;
            Target = target;
            TargetVisible = targetVisible;
        }
    }
}