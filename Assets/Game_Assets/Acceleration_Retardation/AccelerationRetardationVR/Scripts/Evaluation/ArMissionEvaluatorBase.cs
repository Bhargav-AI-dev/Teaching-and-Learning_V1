using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Shared bookkeeping for the three evaluators (first sample, peak and minimum speed, result creation).</summary>
    public abstract class ArMissionEvaluatorBase : ArIMissionEvaluator
    {
        /// <summary>Numeric slack for comparisons against exact fixed-step times and thresholds.</summary>
        public const double Eps = 1e-9;

        protected ArRocketMissionVariant Variant;
        protected ArTelemetrySample First;
        protected ArTelemetrySample Previous;
        protected bool HasFirst;
        protected double Peak;
        protected double Min;
        protected ArMissionResult ResultInternal;
        protected ArMissionEvaluationSnapshot Snap;

        public bool IsFinished { get; protected set; }
        public ArMissionResult Result { get { return ResultInternal; } }
        public ArMissionEvaluationSnapshot Snapshot { get { return Snap; } }

        public void Begin(ArRocketMissionVariant variant)
        {
            if (variant == null) throw new ArgumentNullException(nameof(variant));
            Variant = variant;
            HasFirst = false;
            IsFinished = false;
            ResultInternal = null;
            Snap = default(ArMissionEvaluationSnapshot);
            Peak = 0.0;
            Min = 0.0;
            OnBegin();
        }

        public void Evaluate(in ArTelemetrySample sample)
        {
            if (IsFinished || Variant == null) return;
            if (!HasFirst)
            {
                First = sample;
                HasFirst = true;
                Peak = sample.Speed;
                Min = sample.Speed;
                Previous = sample;
                OnFirst(sample);
                UpdateSnapshot(sample);
                return;
            }
            if (sample.Speed > Peak) Peak = sample.Speed;
            if (sample.Speed < Min) Min = sample.Speed;
            OnSample(Previous, sample);
            Previous = sample;
            UpdateSnapshot(sample);
        }

        public abstract ArMissionSegment SegmentAt(double missionTime);
        public abstract ArBandState BandStateFor(double speed, double acceleration);

        protected virtual void OnBegin() { }
        protected abstract void OnFirst(in ArTelemetrySample first);
        protected abstract void OnSample(in ArTelemetrySample previous, in ArTelemetrySample current);
        protected abstract void UpdateSnapshot(in ArTelemetrySample current);

        protected ArMissionResult NewResult(in ArTelemetrySample current)
        {
            var r = new ArMissionResult
            {
                Level = Variant.level,
                VariantId = Variant.variantId,
                Kind = Variant.kind,
                InitialSpeed = First.Speed,
                FinalSpeed = current.Speed,
                Elapsed = current.MissionTime,
                AverageAcceleration = ArRocketKinematicsSolver.AverageAcceleration(First.Speed, current.Speed, current.MissionTime),
                TargetAverageAcceleration = Variant.targetAcceleration,
                PeakSpeed = Peak,
                MinSpeed = Min,
                Distance = current.Distance
            };
            return r;
        }

        protected void Finish(ArMissionResult result, bool success, ArMissionOutcome outcome)
        {
            result.Success = success;
            result.Outcome = success ? ArMissionOutcome.Success : outcome;
            ResultInternal = result;
            IsFinished = true;
        }
    }
}
