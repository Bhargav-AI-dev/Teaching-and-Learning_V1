using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Something the learner can point at, press or grab: console levers, the alignment stick and push buttons.
    /// Rays (XR controller or mouse) hover and press; grips (XR) or mouse drags grab.
    /// </summary>
    public interface ArIControlInteractable
    {
        Transform Anchor { get; }
        bool Interactable { get; }
        void OnHoverBegin();
        void OnHoverEnd();
        /// <summary>Trigger / click on the control (push buttons).</summary>
        void OnPressed();
        /// <summary>Begins a grab (levers and stick). <paramref name="handWorldPoint"/> is the hand or mouse-plane position.</summary>
        void OnGrabBegin(Vector3 handWorldPoint, int handIndex);
        void OnGrabUpdate(Vector3 handWorldPoint);
        void OnGrabEnd();
        bool IsGrabbed { get; }
        /// <summary>Distance from a world point to the grab handle (used for direct grabbing).</summary>
        float DistanceToHandle(Vector3 worldPoint);
    }
}
