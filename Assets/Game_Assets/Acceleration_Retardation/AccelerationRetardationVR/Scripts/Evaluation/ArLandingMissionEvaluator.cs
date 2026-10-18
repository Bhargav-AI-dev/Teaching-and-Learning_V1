using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Level 3. Stage one is the braking stage (+s points down toward the pad); stage two is a separate final approach.
    /// Touchdown is detected from the FIRST crossing of the pad plane between two samples; contact speed, offset and
    /// tilt are interpolated to that crossing. There is no timer or animation shortcut.
    /// </summary>
    public sealed class ArLandingMissionEvaluator : ArMissionEvaluatorBase
    {
        bool stageOneChecked;
        double stageOneSpeed;
        double stageOneAverage;

        protected override void OnBegin()
        {
            stageOneChecked = false;
            stageOneSpeed = 0.0;
            stageOneAverage = 0.0;
        }

        public double PadPlaneDistance { get { return Variant.LandingStartDistance; } }

        public override ArMissionSegment SegmentAt(double missionTime)
        {
            return missionTime <= Variant.durationSeconds + Eps ? ArMissionSegment.Braking : ArMissionSegment.FinalApproach;
        }

        public override ArBandState BandStateFor(double speed, double acceleration)
        {
            double d = acceleration - Variant.targetAcceleration;
            if (Math.Abs(d) <= Variant.averageAccelerationTolerance + Eps) return ArBandState.Inside;
            return d < 0.0 ? ArBandState.Below : ArBandState.Above;
        }

        protected override void OnFirst(in ArTelemetrySample first) { }

        protected override void OnSample(in ArTelemetrySample previous, in ArTelemetrySample current)
        {
            double t = current.MissionTime;
            double padPlane = Variant.LandingStartDistance;

            if (current.Distance + Eps >= padPlane)
            {
                EvaluateContact(previous, current, padPlane);
                return;
            }

            if (!stageOneChecked && t + Eps >= Variant.durationSeconds)
            {
                stageOneChecked = true;
                stageOneSpeed = current.Speed;
                stageOneAverage = ArRocketKinematicsSolver.AverageAcceleration(First.Speed, current.Speed, t);
                bool speedOk = current.Speed >= Variant.qualificationMin - Eps && current.Speed <= Variant.qualificationMax + Eps;
                bool avgOk = Math.Abs(stageOneAverage - Variant.targetAcceleration) <= Variant.averageAccelerationTolerance + Eps;
                if (!speedOk || !avgOk)
                {
                    var r = Build(current);
                    r.FailureIntervalStart = 0.0;
                    r.FailureIntervalEnd = t;
                    ArMissionOutcome o;
                    if (current.Speed > Variant.qualificationMax) o = ArMissionOutcome.BrakedTooLate;
                    else if (current.Speed <= Eps) o = ArMissionOutcome.StoppedAbovePad;
                    else o = ArMissionOutcome.SpeedBelowTarget;
                    Finish(r, false, o);
                }
                return;
            }

            if (stageOneChecked && t + Eps >= Variant.durationSeconds + Variant.finalApproachTimeLimit)
            {
                var r = Build(current);
                r.FailureIntervalStart = Variant.durationSeconds;
                r.FailureIntervalEnd = t;
                Finish(r, false, current.Speed <= 0.05 ? ArMissionOutcome.StoppedAbovePad : ArMissionOutcome.Timeout);
            }
        }

        void EvaluateContact(in ArTelemetrySample previous, in ArTelemetrySample current, double padPlane)
        {
            double span = current.Distance - previous.Distance;
            double f = span > 0.0 ? (padPlane - previous.Distance) / span : 1.0;
            if (f < 0.0) f = 0.0; else if (f > 1.0) f = 1.0;
            double contactSpeed = previous.Speed + f * (current.Speed - previous.Speed);
            double contactTime = previous.MissionTime + f * (current.MissionTime - previous.MissionTime);
            double offset = previous.LateralOffset + f * (current.LateralOffset - previous.LateralOffset);
            double tilt = previous.TiltDegrees + f * (current.TiltDegrees - previous.TiltDegrees);

            var r = Build(current);
            r.TouchedDown = true;
            r.ContactSpeed = contactSpeed;
            r.ContactTime = contactTime;
            r.ContactOffset = offset;
            r.ContactTilt = tilt;
            r.FinalSpeed = contactSpeed;
            r.Elapsed = contactTime;
            r.Distance = padPlane;
            r.FailureIntervalStart = Math.Max(0.0, contactTime - 1.0);
            r.FailureIntervalEnd = contactTime;

            if (!stageOneChecked)
            {
                // Reached the pad before the braking stage ended: the stage-one speed target was never established.
                r.StageOneSpeed = contactSpeed;
                r.StageOneAverageAcceleration = ArRocketKinematicsSolver.AverageAcceleration(First.Speed, contactSpeed, contactTime);
                r.FailureIntervalStart = 0.0;
                Finish(r, false, contactSpeed > Variant.maxTouchdownSpeed + Eps ? ArMissionOutcome.BrakedTooLate : ArMissionOutcome.SpeedBelowTarget);
                return;
            }

            if (contactSpeed > Variant.maxTouchdownSpeed + Eps) { Finish(r, false, ArMissionOutcome.HardImpact); return; }
            if (Math.Abs(offset) > Variant.maxPadOffset + Eps) { Finish(r, false, ArMissionOutcome.OffPad); return; }
            if (tilt > Variant.maxTiltDegrees + Eps) { Finish(r, false, ArMissionOutcome.TiltExceeded); return; }
            Finish(r, true, ArMissionOutcome.Success);
        }

        ArMissionResult Build(in ArTelemetrySample current)
        {
            var r = NewResult(current);
            r.StageBoundaryTime = Variant.durationSeconds;
            r.StageOneSpeed = stageOneSpeed;
            r.StageOneAverageAcceleration = stageOneAverage;
            r.ContactOffset = current.LateralOffset;
            r.ContactTilt = current.TiltDegrees;
            return r;
        }

        protected override void UpdateSnapshot(in ArTelemetrySample current)
        {
            double t = current.MissionTime;
            Snap.Elapsed = t;
            Snap.Speed = current.Speed;
            Snap.Acceleration = current.Acceleration;
            Snap.PeakSpeed = Peak;
            Snap.MinSpeed = Min;
            Snap.Segment = SegmentAt(t);
            Snap.BandState = BandStateFor(current.Speed, current.Acceleration);
            Snap.Qualifying = Snap.Segment == ArMissionSegment.Braking
                ? Snap.BandState == ArBandState.Inside
                : current.Speed <= Variant.maxTouchdownSpeed + Eps;
            Snap.TimeRemaining = Snap.Segment == ArMissionSegment.Braking
                ? Math.Max(0.0, Variant.durationSeconds - t)
                : Math.Max(0.0, Variant.durationSeconds + Variant.finalApproachTimeLimit - t);
            Snap.DistanceToPad = Math.Max(0.0, Variant.LandingStartDistance - current.Distance);
            Snap.LateralOffset = current.LateralOffset;
            Snap.TiltDegrees = current.TiltDegrees;
            Snap.Finished = IsFinished;
        }
    }
}
