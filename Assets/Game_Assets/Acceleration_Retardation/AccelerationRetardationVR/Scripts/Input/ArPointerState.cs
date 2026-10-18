using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>One pointing device per frame: an XR controller ray (index 0 left, 1 right) or the mouse (index 2).</summary>
    public struct ArPointerState
    {
        public bool Active;
        public bool IsMouse;
        public int Hand;
        public Vector3 Origin;
        public Vector3 Direction;
        /// <summary>Trigger / left mouse button went down this frame.</summary>
        public bool PressedThisFrame;
        public bool Pressed;
        /// <summary>Grip (XR) went down / up this frame; the mouse uses the press edge to start a drag-grab.</summary>
        public bool GripPressedThisFrame;
        public bool GripPressed;
        public bool GripReleasedThisFrame;
        public bool PressReleasedThisFrame;

        public Ray Ray { get { return new Ray(Origin, Direction); } }
    }
}
