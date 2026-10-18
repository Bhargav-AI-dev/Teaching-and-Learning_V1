using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Raw (unrounded) result of one mission attempt, produced by an evaluator.</summary>
    [Serializable]
    public sealed class ArMissionResult
    {
        public int Level;
        public string VariantId;
        public ArMissionKind Kind;
        public bool Success;
        public ArMissionOutcome Outcome;

        public double InitialSpeed;
        /// <summary>Speed at the evaluation boundary (end of the ramp / braking stage / run).</summary>
        public double FinalSpeed;
        public double Elapsed;
        /// <summary>(vFinal - vInitial) / elapsedTime over the evaluated stage.</summary>
        public double AverageAcceleration;
        public double TargetAverageAcceleration;
        public double PeakSpeed;
        public double MinSpeed;
        public double Distance;
        /// <summary>Fraction (0..1) of active time inside the acceleration band (Level 1).</summary>
        public double BandOccupancy;
        public double BestCruiseStreak;
        /// <summary>Time of the stage evaluation boundary (ramp end, 7 s braking end), seconds.</summary>
        public double StageBoundaryTime;

        // Stage boundary values (Level 2 ramp, Level 3 braking stage; equal to the final values in Level 1).
        public double StageOneSpeed;
        public double StageOneAverageAcceleration;

        // Level 3 final approach.
        public bool TouchedDown;
        public double ContactSpeed;
        public double ContactOffset;
        public double ContactTilt;
        public double ContactTime;

        /// <summary>Interval (seconds) in which the failure happened, for graph highlighting. Equal values mean none.</summary>
        public double FailureIntervalStart;
        public double FailureIntervalEnd;

        public int AttemptNumber;
        /// <summary>The learner's prediction (rise, flat, fall) recorded before the run, or empty.</summary>
        public string Prediction = string.Empty;
        public string ActualTrend = string.Empty;
    }
}
