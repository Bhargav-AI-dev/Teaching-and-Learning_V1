using System;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>A labelled stretch of the course measured in metres along the ride path.</summary>
    [Serializable]
    public sealed class NumTrackSectionDefinition
    {
        public string id = "section";
        public string displayName = "Section";
        public NumTrackSectionKind kind = NumTrackSectionKind.Climb;
        [Min(0f)] public float startDistance;
        [Min(0f)] public float endDistance;
        [Tooltip("Assessed sections are pure gravity + resistance: no drive and no safety minimum speed.")]
        public bool assessed = true;
        [Tooltip("Speed-controlled sections (station, transfer, lift, return) hold this speed, m/s.")]
        [Min(0f)] public float controlledSpeed;
        [Tooltip("Brake sections: constant deceleration while moving, m/s^2.")]
        [Min(0f)] public float brakeDeceleration;
        [Tooltip("Powered sections change speed by at most this much per second (3 = gentle lift, 8 = launch), m/s^2.")]
        [Min(0.1f)] public float maxControlledAcceleration = 3f;
        public Color color = Color.white;

        public float Length => Mathf.Max(0f, endDistance - startDistance);
        public bool Contains(float d) { return d >= startDistance && d < endDistance; }

        public NumTrackSectionDefinition Clone() { return (NumTrackSectionDefinition)MemberwiseClone(); }

        public string Validate()
        {
            if (string.IsNullOrEmpty(id)) return "section without id";
            if (endDistance <= startDistance) return $"section {id} has end {endDistance} <= start {startDistance}";
            if (assessed && kind.IsPowered()) return $"section {id} is powered but marked assessed";
            if (!kind.IsBrake() && brakeDeceleration > 0f) return $"section {id} brakes but is not a brake section";
            if (kind.IsPowered() && controlledSpeed <= 0f) return $"powered section {id} has no controlled speed";
            return null;
        }
    }
}