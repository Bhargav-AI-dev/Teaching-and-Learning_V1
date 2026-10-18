using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Abstract control command shared by XR and desktop input. All values are normalised.
    /// Throttle: Level 1 uses 0..1, Level 2 uses -1..1 (centre detent at 0). Brake: 0..1 (Level 3). Lateral: -1..1.
    /// </summary>
    [Serializable]
    public readonly struct ArRocketControlCommand
    {
        public readonly float Throttle;
        public readonly float Brake;
        public readonly float Lateral;

        public ArRocketControlCommand(float throttle, float brake, float lateral)
        {
            Throttle = throttle < -1f ? -1f : (throttle > 1f ? 1f : throttle);
            Brake = brake < 0f ? 0f : (brake > 1f ? 1f : brake);
            Lateral = lateral < -1f ? -1f : (lateral > 1f ? 1f : lateral);
        }

        public static ArRocketControlCommand Idle { get { return new ArRocketControlCommand(0f, 0f, 0f); } }
    }
}
