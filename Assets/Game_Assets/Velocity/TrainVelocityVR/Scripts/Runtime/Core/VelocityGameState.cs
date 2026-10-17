namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Every legal flow state of the Train Velocity VR activity.</summary>
    public enum VelocityGameState
    {
        Boot,
        Introduction,
        LevelBriefing,
        LevelReady,
        LevelRunning,
        LevelFailed,
        FailureReplay,
        VariantTransition,
        LevelComplete,
        SuccessReplay,
        FinalQuiz,
        QuizResult,
        TopicComplete,
        Paused,
        /// <summary>Level 1 question after the race ("Which train is faster?").</summary>
        LevelQuestion
    }
}