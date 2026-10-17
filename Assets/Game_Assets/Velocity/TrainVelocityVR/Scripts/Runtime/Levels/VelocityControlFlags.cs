using System;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Which physical controls a level uses. Unused controls are hidden for that level.</summary>
    [Flags]
    public enum VelocityControlFlags
    {
        None = 0,
        DirectionLevers = 1,
        StartSignal = 2,
        CrossingSignal = 4,
        StationGates = 8,
        EmergencyBrake = 16
    }
}