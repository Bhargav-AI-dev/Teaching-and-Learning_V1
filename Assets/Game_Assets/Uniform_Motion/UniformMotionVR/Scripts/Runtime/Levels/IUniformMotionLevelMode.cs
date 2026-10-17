namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Prepare / Demonstrate / Predict / Launch / Evaluate / Reset contract of one level.</summary>
    public interface IUniformMotionLevelMode
    {
        UniformMotionLevelId Id { get; }
        bool HasDemonstration { get; }
        void Prepare(UniformMotionChallengeVariant variant);
        void Demonstrate();
        void BeginPrediction();
        bool SubmitPrediction();
        bool TryLaunch(out string problem);
        UniformMotionAttemptResult Evaluate(UniformRunOutcome outcome);
        void ResetLevel();
    }
}