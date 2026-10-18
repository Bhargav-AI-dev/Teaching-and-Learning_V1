using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Authoritative one-dimensional motion state. Units: seconds, metres, metres per second, metres per second squared.
    /// <see cref="Acceleration"/> is the net along-path acceleration actually applied during the step that produced this
    /// state (zero for the initial state). The speed is never negative.
    /// </summary>
    [Serializable]
    public readonly struct ArRocketMotionState
    {
        public readonly long StepIndex;
        public readonly double Time;
        public readonly double Distance;
        public readonly double Speed;
        public readonly double Acceleration;

        public ArRocketMotionState(long stepIndex, double time, double distance, double speed, double acceleration)
        {
            StepIndex = stepIndex;
            Time = time;
            Distance = distance;
            Speed = speed;
            Acceleration = acceleration;
        }

        public static ArRocketMotionState Initial(double initialSpeed)
        {
            return new ArRocketMotionState(0, 0.0, 0.0, initialSpeed < 0.0 ? 0.0 : initialSpeed, 0.0);
        }
    }
}
