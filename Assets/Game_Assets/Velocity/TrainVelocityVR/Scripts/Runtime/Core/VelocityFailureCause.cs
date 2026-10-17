namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Why a challenge attempt ended in failure. Used for causal feedback and hints.</summary>
    public enum VelocityFailureCause
    {
        None,
        RailEnd,
        WrongDirection,
        MissedCheckpoint,
        OvertookEarly,
        CheckpointTiming,
        Collision,
        Timeout,
        RedSignal,
        CrossingConflict,
        StationOvershoot,
        PrematureGate,
        OrderNotMet,
        DangerZone,
        WrongStation,
        UnresolvedReversal,
        WrongAnswer
    }
}