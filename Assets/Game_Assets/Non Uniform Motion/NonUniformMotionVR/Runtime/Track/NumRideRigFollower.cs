using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Keeps the XR Origin (never the tracked camera) on the seat anchor. Horizon stabilisation blends the rig's pitch
    /// and roll toward level so the world horizon stays calm while the cart frame still moves with the track; yaw
    /// follows the cart smoothly with no snapping.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class NumRideRigFollower : MonoBehaviour
    {
        public Transform seatAnchor;
        public Transform rig;
        [Range(0f, 1f)] public float horizonStabilization = 0.6f;
        public bool follow = true;

        void LateUpdate()
        {
            if (!follow || seatAnchor == null || rig == null) return;
            Snap();
        }

        public void Snap()
        {
            Vector3 fwd = seatAnchor.forward;
            Vector3 flat = new Vector3(fwd.x, 0f, fwd.z);
            Quaternion level = flat.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(flat.normalized, Vector3.up) : rig.rotation;
            Quaternion rot = Quaternion.Slerp(seatAnchor.rotation, level, horizonStabilization);
            rig.SetPositionAndRotation(seatAnchor.position, rot);
        }
    }
}