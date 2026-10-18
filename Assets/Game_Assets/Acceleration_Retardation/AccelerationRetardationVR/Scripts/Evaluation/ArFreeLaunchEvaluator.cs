using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Level 1. The rocket speeds up steadily from rest for the burn time; at burn-out its height is compared with the target height.
    /// Below the target is FellShort, above is Overshot, within the tolerance is Success. Mass is never used.
    /// </summary>
    public sealed class ArFreeLaunchEvaluator : ArMissionEvaluatorBase, ArIExternallyFinishable
    {
        public override ArMissionSegment SegmentAt(double missionTime)
        {
            return missionTime <= Variant.durationSeconds + Eps ? ArMissionSegment.Ramp : ArMissionSegment.Complete;
        }

        public override ArBandState BandStateFor(double speed, double acceleration) { return ArBandState.None; }

        protected override void OnFirst(in ArTelemetrySample first) { }

        protected override void OnSample(in ArTelemetrySample previous, in ArTelemetrySample current)
        {
            if (current.MissionTime + Eps < Variant.durationSeconds) return;
            Conclude(current);
        }

        void Conclude(in ArTelemetrySample current)
        {
            double error = current.Distance - Variant.targetHeight;
            bool ok = Math.Abs(error) <= Variant.heightTolerance + Eps;
            var r = NewResult(current);
            r.StageBoundaryTime = Variant.durationSeconds;
            r.StageOneSpeed = current.Speed;
            r.StageOneAverageAcceleration = r.AverageAcceleration;
            r.FailureIntervalStart = 0.0; r.FailureIntervalEnd = current.MissionTime;
            Finish(r, ok, error < 0.0 ? ArMissionOutcome.FellShort : ArMissionOutcome.Overshot);
        }

        public void ForceFinish(bool success, ArMissionOutcome outcome)
        {
            if (IsFinished || !HasFirst) return;
            var r = NewResult(Previous);
            Finish(r, success, outcome);
        }

        protected override void UpdateSnapshot(in ArTelemetrySample current)
        {
            Snap.Elapsed = current.MissionTime;
            Snap.Speed = current.Speed;
            Snap.Acceleration = current.Acceleration;
            Snap.PeakSpeed = Peak;
            Snap.MinSpeed = Min;
            Snap.Segment = SegmentAt(current.MissionTime);
            Snap.BandState = ArBandState.None;
            Snap.Altitude = current.Distance;
            Snap.TimeRemaining = Math.Max(0.0, Variant.durationSeconds - current.MissionTime);
            Snap.Finished = IsFinished;
        }
    }
}