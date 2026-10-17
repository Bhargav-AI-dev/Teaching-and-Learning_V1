using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Immutable telemetry snapshot for one train.</summary>
    public readonly struct VelocityTrainRuntimeState
    {
        public readonly VelocityTrainId Id;
        public readonly float Time;
        public readonly float TargetSpeed;
        public readonly float CurrentSpeed;
        public readonly int DirectionSign;
        public readonly float SignedVelocity;
        public readonly Vector3 WorldVelocity;
        public readonly float RailDistance;
        public readonly int RailIndex;
        public readonly bool Selected;
        public readonly bool Braking;
        public readonly bool Stopped;
        public readonly bool Arrived;
        public readonly bool Failed;
        public readonly bool Emergency;
        public readonly float DistanceTravelled;
        public readonly float Displacement;

        public VelocityTrainRuntimeState(VelocityTrainId id, float time, float targetSpeed, float currentSpeed, int directionSign,
            float signedVelocity, Vector3 worldVelocity, float railDistance, int railIndex, bool selected, bool braking,
            bool stopped, bool arrived, bool failed, bool emergency, float distanceTravelled, float displacement)
        {
            Id = id; Time = time; TargetSpeed = targetSpeed; CurrentSpeed = currentSpeed; DirectionSign = directionSign;
            SignedVelocity = signedVelocity; WorldVelocity = worldVelocity; RailDistance = railDistance; RailIndex = railIndex;
            Selected = selected; Braking = braking; Stopped = stopped; Arrived = arrived; Failed = failed; Emergency = emergency;
            DistanceTravelled = distanceTravelled; Displacement = displacement;
        }
    }
}