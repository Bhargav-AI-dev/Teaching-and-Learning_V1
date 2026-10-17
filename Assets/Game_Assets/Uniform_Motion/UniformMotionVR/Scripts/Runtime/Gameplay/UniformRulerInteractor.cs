using System;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Converts a ray hit on the rail/ruler into a snapped, bounded ruler coordinate.</summary>
    public sealed class UniformRulerInteractor : UniformPointerTarget
    {
        [SerializeField] internal UniformLaneRail rail;
        [SerializeField] internal float step = 0.5f;

        bool accepting;

        public event Action<float> CoordinatePicked;

        public bool Accepting { get => accepting; set { accepting = value; if (!value) SetHovered(false); } }
        public override bool IsInteractable => isActiveAndEnabled && accepting;

        public float ToCoordinate(Vector3 worldPoint)
        {
            float c = UniformMotionMath.SnapToStep(rail.Coordinate(worldPoint), step);
            return Mathf.Clamp(c, 0f, rail.Length);
        }

        public float Nudge(float current, int direction)
        {
            return Mathf.Clamp(UniformMotionMath.SnapToStep(current + direction * step, step), 0f, rail.Length);
        }

        public override void Press(Vector3 hitPoint)
        {
            if (!IsInteractable) return;
            CoordinatePicked?.Invoke(ToCoordinate(hitPoint));
        }
    }
}