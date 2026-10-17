using UnityEngine;

namespace TeachingAndLearning.VelocityVR.Tests
{
    /// <summary>Scriptable train view for objective rule tests (no scene needed).</summary>
    public sealed class VelocityFakeTrainView : IVelocityTrainView
    {
        public VelocityTrainId Id { get; set; }
        public float RailDistance { get; set; }
        public float CurrentSpeed { get; set; }
        public float TargetSpeed { get; set; }
        public int DirectionSign { get; set; } = 1;
        public float LengthMetres { get; set; } = 23.8f;
        public float RailMinimum { get; set; } = -1000f;
        public float RailMaximum { get; set; } = 1000f;
        public float DistanceTravelled { get; set; }
        public float StartDistance { get; set; }
        public Vector3 Axis { get; set; } = Vector3.right;
        public float SignedVelocity => CurrentSpeed * DirectionSign;
        public bool IsStopped => CurrentSpeed <= 0.05f;
        public float Displacement => RailDistance - StartDistance;
        public Vector3 WorldVelocity => Axis * SignedVelocity;

        public VelocityFakeTrainView(VelocityTrainId id, float start, float speed, int dir = 1)
        {
            Id = id; RailDistance = start; StartDistance = start; CurrentSpeed = speed; TargetSpeed = speed; DirectionSign = dir;
        }

        public void Advance(float dt)
        {
            float d = SignedVelocity * dt;
            RailDistance += d;
            DistanceTravelled += Mathf.Abs(d);
        }
    }
}