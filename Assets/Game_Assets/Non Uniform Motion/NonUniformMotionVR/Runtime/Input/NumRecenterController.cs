using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Seated recenter: shifts the camera offset so the tracked head sits on the seat eye point facing the
    /// cart's forward. Desktop: resets the look direction.</summary>
    public sealed class NumRecenterController : MonoBehaviour
    {
        public Transform rig;
        public Transform cameraOffset;
        public Transform head;
        public NumDesktopInteractionDriver desktop;

        public void Recenter(bool xr)
        {
            if (!xr) { if (desktop != null) desktop.ResetLook(); return; }
            if (rig == null || cameraOffset == null || head == null) return;
            Vector3 local = head.localPosition;
            float yaw = head.localEulerAngles.y;
            cameraOffset.localRotation = Quaternion.Euler(0f, -yaw, 0f);
            cameraOffset.localPosition = -(cameraOffset.localRotation * local);
        }
    }
}