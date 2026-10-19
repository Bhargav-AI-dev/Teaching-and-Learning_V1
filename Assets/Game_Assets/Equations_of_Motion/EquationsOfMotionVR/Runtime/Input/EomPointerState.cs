using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>One pointer per frame: XR left (slot 0), XR right (slot 1) or mouse (slot 2).</summary>
    public struct EomPointerState
    {
        public bool Active;
        public bool IsMouse;
        public int Slot;
        public Vector3 Origin;
        public Vector3 Direction;
        public Vector3 GripPosition;
        public bool Trigger, TriggerDown, TriggerUp;
        public bool Grip, GripDown, GripUp;
        public Ray Ray { get { return new Ray(Origin, Direction.sqrMagnitude > 0f ? Direction.normalized : Vector3.forward); } }
    }
}