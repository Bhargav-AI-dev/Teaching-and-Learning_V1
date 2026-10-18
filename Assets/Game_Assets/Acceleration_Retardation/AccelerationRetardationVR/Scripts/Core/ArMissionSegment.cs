namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Which part of a mission a telemetry sample belongs to (graph colouring and phase boundaries).</summary>
    public enum ArMissionSegment
    {
        Idle = 0,
        /// <summary>Level 1 launch or the Level 2 acceleration ramp.</summary>
        Ramp = 1,
        /// <summary>Level 2 constant-speed hold.</summary>
        Cruise = 2,
        /// <summary>Level 3 braking stage (the +40 to +5 m/s part).</summary>
        Braking = 3,
        /// <summary>Level 3 separate final-approach / touchdown stage.</summary>
        FinalApproach = 4,
        Complete = 5
    }
}
