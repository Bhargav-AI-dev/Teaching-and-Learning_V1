using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Keeps cockpit panels at the seat's eye point, turned with the cart's heading only (level, no roll), so
    /// questions stay at a comfortable reading distance wherever the cart stops.</summary>
    [DefaultExecutionOrder(110)]
    public sealed class NumFollowAnchor : MonoBehaviour
    {
        public Transform target;
        public bool yawOnly = true;
        [Tooltip("Also follow the target's pitch (never its roll), so panels keep the same place in view when the cart stops on a slope.")]
        public bool followPitch;

        void LateUpdate() { Snap(); }

        public void Snap()
        {
            if (target == null) return;
            Vector3 f = target.forward;
            Vector3 flat = new Vector3(f.x, 0f, f.z);
            Quaternion rot;
            if (followPitch) rot = Quaternion.LookRotation(f, Vector3.up);
            else rot = yawOnly && flat.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(flat.normalized, Vector3.up) : target.rotation;
            transform.SetPositionAndRotation(target.position, rot);
        }
    }
}