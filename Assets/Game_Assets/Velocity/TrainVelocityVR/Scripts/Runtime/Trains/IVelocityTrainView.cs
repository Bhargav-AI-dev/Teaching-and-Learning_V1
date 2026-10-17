using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Read-only view of one train used by objectives, so objective rules can be tested with fakes.</summary>
    public interface IVelocityTrainView
    {
        VelocityTrainId Id { get; }
        float RailDistance { get; }
        float SignedVelocity { get; }
        float CurrentSpeed { get; }
        float TargetSpeed { get; }
        int DirectionSign { get; }
        float LengthMetres { get; }
        bool IsStopped { get; }
        float RailMinimum { get; }
        float RailMaximum { get; }
        float DistanceTravelled { get; }
        float Displacement { get; }
        Vector3 WorldVelocity { get; }
    }
}