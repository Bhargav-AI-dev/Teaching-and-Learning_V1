using System;

namespace TeachingAndLearning.VelocityVR
{
    [Flags]
    public enum VelocityReplayFlags : ushort
    {
        None = 0,
        Start = 1,
        EmergencyBrake = 2,
        Final = 4
    }
}