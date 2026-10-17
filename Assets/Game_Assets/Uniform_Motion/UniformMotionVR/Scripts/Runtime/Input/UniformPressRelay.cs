using System;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Plain pointer target that forwards a press (the ball on its rack, the launcher socket).</summary>
    public sealed class UniformPressRelay : UniformPointerTarget
    {
        bool interactable = true;
        public event Action Pressed;

        public bool Interactable { get => interactable; set { interactable = value; if (!value) SetHovered(false); } }
        public override bool IsInteractable => isActiveAndEnabled && interactable;

        public override void Press(Vector3 hitPoint) { if (IsInteractable) Pressed?.Invoke(); }
    }
}