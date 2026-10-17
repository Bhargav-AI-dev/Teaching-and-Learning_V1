using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Base of the desktop and XR input drivers polled by <see cref="NumInputRouter"/>.</summary>
    public abstract class NumInputSource : MonoBehaviour
    {
        public abstract bool Available { get; }
        public abstract bool IsXR { get; }
        public abstract bool PointerAvailable { get; }
        public abstract Ray PointerRay { get; }
        public abstract bool PointerPressed { get; }
        /// <summary>Reads this frame's input and appends the commands it produced.</summary>
        public abstract void Poll(List<NumInteractionCommand> commands);
        public virtual void SetActiveMode(bool active) { }
        public virtual void ShowPointer(bool hit, Vector3 point, bool interactable) { }
        public virtual void Pulse(bool left, float amplitude, float duration) { }
        public virtual bool GripHeld(bool left) { return false; }
    }
}