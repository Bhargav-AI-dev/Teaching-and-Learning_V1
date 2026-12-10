namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>The lesson's states (§13). Only SkyBridgeGameFlow changes state, through SkyBridgeStateTransitions.
    /// Pause is not a state: it is an orthogonal flag that freezes the clock and animations.</summary>
    public enum SkyBridgeGameState
    {
        Boot,
        Intro,
        LevelBriefing,
        OptionalLifeQuestion,
        AtCheckpoint,
        RepairInput,
        Building,
        ReadyToCross,
        Traversing,
        IntervalEvidence,
        LevelComplete,
        ReplayEvidence,
        Collapse,
        SafeRespawn,
        FailureFeedback,
        RecoveryQuestion,
        SpendLife,
        VariantReset,
        LevelFailed,
        RestartLevel,
        FinalQuiz,
        QuizResult,
        TopicComplete,
        Remediation
    }
}
