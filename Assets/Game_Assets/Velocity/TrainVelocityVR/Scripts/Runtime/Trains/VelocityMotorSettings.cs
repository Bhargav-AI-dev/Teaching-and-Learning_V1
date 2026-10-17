using System;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Numbers the motor needs; copied from the tuning profile so the motor stays pure and testable.</summary>
    [Serializable]
    public struct VelocityMotorSettings
    {
        public float maximumSpeed;
        public float throttleAdjustRate;
        public float acceleration;
        public float braking;
        public float emergencyBraking;
        public float stopThreshold;

        public VelocityMotorSettings(float maximumSpeed, float throttleAdjustRate, float acceleration, float braking, float emergencyBraking, float stopThreshold)
        {
            this.maximumSpeed = maximumSpeed;
            this.throttleAdjustRate = throttleAdjustRate;
            this.acceleration = acceleration;
            this.braking = braking;
            this.emergencyBraking = emergencyBraking;
            this.stopThreshold = stopThreshold;
        }

        public static VelocityMotorSettings Default => new VelocityMotorSettings(8f, 3f, 2f, 3f, 8f, 0.05f);
    }
}