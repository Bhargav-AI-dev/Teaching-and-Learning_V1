using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Walkable floor (deck, boardwalk): point at it and press trigger / click to teleport there.</summary>
    public sealed class UniformTeleportSurface : UniformPointerTarget
    {
        [SerializeField] internal UniformLocomotion locomotion;

        public override bool IsInteractable => isActiveAndEnabled && locomotion != null && locomotion.MovementEnabled;

        public override void Press(Vector3 hitPoint)
        {
            if (IsInteractable) locomotion.TeleportTo(hitPoint);
        }
    }
}