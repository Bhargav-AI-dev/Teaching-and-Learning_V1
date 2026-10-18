using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Level 2. Passive: the flow decides when the climb starts, when the alert appears and when the run ends, because those depend on
    /// the learner's dial choice. The evaluator labels the segments, publishes the live snapshot and builds the result when told to finish.
    /// </summary>
    public sealed class ArHoverClimbEvaluator : ArMissionEvaluatorBase, ArIExternallyFinishable
    {
        /// <summary>The segment applied to new samples (set by the flow as the stage changes).</summary>
        public ArMissionSegment CurrentSegment = ArMissionSegment.Ramp;
        /// <summary>Mission time at which the current climb ends, or a negative value when no climb is running.</summary>
        public double ClimbEndTime = -1.0;

        protected override void OnBegin()
        {
            CurrentSegment = ArMissionSegment.Ramp;
            ClimbEndTime = -1.0;
        }

        public override ArMissionSegment SegmentAt(double missionTime) { return CurrentSegment; }
        public override ArBandState BandStateFor(double speed, double acceleration) { return ArBandState.None; }
        protected override void OnFirst(in ArTelemetrySample first) { }
        protected override void OnSample(in ArTelemetrySample previous, in ArTelemetrySample current) { }

        public void ForceFinish(bool success, ArMissionOutcome outcome)
        {
            if (IsFinished || !HasFirst) return;
            var r = NewResult(Previous);
            r.StageBoundaryTime = Previous.MissionTime;
            r.StageOneSpeed = Previous.Speed;
            Finish(r, success, outcome);
        }

        protected override void UpdateSnapshot(in ArTelemetrySample current)
        {
            Snap.Elapsed = current.MissionTime;
            Snap.Speed = current.Speed;
            Snap.Acceleration = current.Acceleration;
            Snap.PeakSpeed = Peak;
            Snap.MinSpeed = Min;
            Snap.Segment = CurrentSegment;
            Snap.Altitude = current.Distance;
            Snap.TimeRemaining = ClimbEndTime < 0.0 ? Variant.durationSeconds : Math.Max(0.0, ClimbEndTime - current.MissionTime);
            Snap.Finished = IsFinished;
        }
    }
}