namespace TeachingAndLearning.UniformMotionVR
{
    public enum UniformPredictionKind { TravelTime, FuturePosition }

    /// <summary>Immutable evidence of one attempt: prediction and physical interception are scored separately.</summary>
    public sealed class UniformMotionAttemptResult
    {
        public readonly UniformMotionLevelId Level;
        public readonly string VariantId;
        public readonly UniformPredictionKind Kind;
        public readonly float Predicted;
        public readonly float Correct;
        public readonly float PredictionError;
        public readonly bool PredictionCorrect;
        public readonly bool Hit;
        public readonly float HitTime;
        public readonly float ExpectedTime;
        public readonly float TemporalError;
        public readonly float SpatialErrorAtT;
        public readonly UniformFailureReason Reason;

        public UniformMotionAttemptResult(UniformMotionLevelId level, string variantId, UniformPredictionKind kind, float predicted, float correct,
            bool predictionCorrect, bool hit, float hitTime, float expectedTime, float spatialErrorAtT, UniformFailureReason reason)
        {
            Level = level;
            VariantId = variantId;
            Kind = kind;
            Predicted = predicted;
            Correct = correct;
            PredictionError = UniformMotionMath.SpatialError(predicted, correct);
            PredictionCorrect = predictionCorrect;
            Hit = hit;
            HitTime = hitTime;
            ExpectedTime = expectedTime;
            TemporalError = hit ? UniformMotionMath.TemporalError(hitTime, expectedTime) : float.PositiveInfinity;
            SpatialErrorAtT = spatialErrorAtT;
            Reason = reason;
        }

        public bool Success => Reason == UniformFailureReason.None;
    }
}