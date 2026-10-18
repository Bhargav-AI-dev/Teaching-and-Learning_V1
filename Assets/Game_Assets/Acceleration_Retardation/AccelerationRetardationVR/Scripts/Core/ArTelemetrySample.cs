using System;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>One authoritative telemetry sample. Created from the solver state; never from rendered transforms.</summary>
    [Serializable]
    public readonly struct ArTelemetrySample
    {
        public readonly double MissionTime;
        public readonly double Distance;
        public readonly double Speed;
        public readonly double Acceleration;
        public readonly float ControlInput;
        public readonly ArMissionSegment Segment;
        public readonly ArBandState BandState;
        public readonly Vector3 RocketWorldPosition;
        public readonly double LateralOffset;
        public readonly double TiltDegrees;
        public readonly string VariantId;

        public ArTelemetrySample(double missionTime, double distance, double speed, double acceleration, float controlInput,
            ArMissionSegment segment, ArBandState bandState, Vector3 rocketWorldPosition, double lateralOffset, double tiltDegrees, string variantId)
        {
            MissionTime = missionTime;
            Distance = distance;
            Speed = speed;
            Acceleration = acceleration;
            ControlInput = controlInput;
            Segment = segment;
            BandState = bandState;
            RocketWorldPosition = rocketWorldPosition;
            LateralOffset = lateralOffset;
            TiltDegrees = tiltDegrees;
            VariantId = variantId;
        }
    }
}
