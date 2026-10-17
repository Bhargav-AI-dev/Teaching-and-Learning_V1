namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Scores the prediction and the physical interception separately; both must pass. A lucky hit with a
    /// wrong prediction is a failure, and so is a correct prediction whose ball misses.</summary>
    public static class UniformMotionAttemptEvaluator
    {
        public static UniformMotionAttemptResult EvaluateTravelTime(string variantId, float predictedTime, float correctTime,
            bool hitActiveTarget, bool hitOtherTarget, float hitTime, float timeTolerance)
        {
            bool predictionOk = UniformMotionMath.SpatialError(predictedTime, correctTime) <= timeTolerance + 1e-4f;
            bool timingOk = hitActiveTarget && UniformMotionMath.TemporalError(hitTime, correctTime) <= timeTolerance + 1e-4f;
            UniformFailureReason reason;
            if (!predictionOk) reason = UniformFailureReason.WrongTime;
            else if (hitOtherTarget) reason = UniformFailureReason.WrongTarget;
            else if (!hitActiveTarget) reason = UniformFailureReason.MissedHit;
            else if (!timingOk) reason = UniformFailureReason.TemporalMiss;
            else reason = UniformFailureReason.None;
            return new UniformMotionAttemptResult(UniformMotionLevelId.Level1StationaryTargets, variantId, UniformPredictionKind.TravelTime,
                predictedTime, correctTime, predictionOk, hitActiveTarget, hitTime, correctTime, 0f, reason);
        }

        public static UniformMotionAttemptResult EvaluateInterception(UniformMotionLevelId level, string variantId, float predictedX, float correctX,
            bool hit, float hitTime, float horizon, float spatialErrorAtT, float positionTolerance, float timeTolerance)
        {
            bool predictionOk = UniformMotionMath.SpatialError(predictedX, correctX) <= positionTolerance + 1e-4f;
            bool timingOk = hit && UniformMotionMath.TemporalError(hitTime, horizon) <= timeTolerance + 1e-4f;
            UniformFailureReason reason;
            if (!predictionOk) reason = UniformFailureReason.WrongMarker;
            else if (!hit) reason = UniformFailureReason.MissedHit;
            else if (!timingOk) reason = UniformFailureReason.TemporalMiss;
            else reason = UniformFailureReason.None;
            return new UniformMotionAttemptResult(level, variantId, UniformPredictionKind.FuturePosition, predictedX, correctX, predictionOk,
                hit, hitTime, horizon, spatialErrorAtT, reason);
        }
    }
}