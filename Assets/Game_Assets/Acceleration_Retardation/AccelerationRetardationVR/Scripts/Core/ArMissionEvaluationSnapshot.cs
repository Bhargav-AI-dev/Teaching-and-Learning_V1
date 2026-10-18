using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Live evaluator state used by the HUD. All values come from telemetry samples, unrounded.</summary>
    [Serializable]
    public struct ArMissionEvaluationSnapshot
    {
        public double Elapsed;
        public double Speed;
        public double Acceleration;
        public double PeakSpeed;
        public double MinSpeed;
        public double BandOccupancy;
        public double CruiseStreak;
        public double CruiseStreakRequired;
        public ArMissionSegment Segment;
        public ArBandState BandState;
        public bool Qualifying;
        /// <summary>Time remaining in the current stage/deadline, seconds (never negative).</summary>
        public double TimeRemaining;
        /// <summary>Remaining path distance to the pad plane (Level 3), metres.</summary>
        public double DistanceToPad;
        /// <summary>Levels 1-2: height above the launch pad in metres.</summary>
        public double Altitude;
        public double LateralOffset;
        public double TiltDegrees;
        public bool Finished;
    }
}