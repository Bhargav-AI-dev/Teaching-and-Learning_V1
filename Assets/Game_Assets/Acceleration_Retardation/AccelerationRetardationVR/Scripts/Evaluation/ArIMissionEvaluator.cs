namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Evaluates a mission from authoritative telemetry samples (one per fixed step) and the mission variant.
    /// Evaluators never read UI text or presentation transforms.
    /// </summary>
    public interface ArIMissionEvaluator
    {
        void Begin(ArRocketMissionVariant variant);
        /// <summary>Feeds the next sample. The first sample is the initial state at t = 0.</summary>
        void Evaluate(in ArTelemetrySample sample);
        bool IsFinished { get; }
        ArMissionResult Result { get; }
        ArMissionEvaluationSnapshot Snapshot { get; }
        /// <summary>Segment (phase boundary) that applies at the given mission time.</summary>
        ArMissionSegment SegmentAt(double missionTime);
        /// <summary>Target-band state for a speed/acceleration pair (used to label telemetry samples).</summary>
        ArBandState BandStateFor(double speed, double acceleration);
    }
}
