namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>States of the lesson. Pause is an overlay flag, not a state.</summary>
    public enum NumGameState
    {
        Boot = 0,
        Introduction = 1,
        Prediction = 2,
        Ride = 3,
        CheckpointPause = 4,
        LevelFeedback = 5,
        LevelComplete = 6,
        FinalQuiz = 7,
        Transition = 8
    }
}