using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Keeps the world-space UI group near the learner: follows the head position smoothly and only re-centres its yaw when the
    /// learner has turned well away. The reference height is clamped to at least minEyeHeight above the floor, so panels never
    /// end up on the ground when the headset is not tracking. Never moves the camera.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class NSLazyFollow : MonoBehaviour
    {
        public Transform head;
        public float yawThreshold = 40f;
        public float yawSpeed = 3f;
        public float positionSpeed = 6f;
        public float heightOffset = -0.05f;
        [Tooltip("Floor height of the track (m).")]
        public float floorY = 0f;
        [Tooltip("Panels are placed as if the eye were at least this high above the floor.")]
        public float minEyeHeight = 1.2f;

        float yaw;
        bool turning;

        void OnEnable() { Recenter(); }

        Vector3 Anchor()
        {
            var p = head.position;
            p.y = Mathf.Max(p.y, floorY + minEyeHeight) + heightOffset;
            return p;
        }

        /// <summary>Snaps the panel group straight in front of the current view (call when a dialog opens).</summary>
        public void Recenter()
        {
            if (head == null) return;
            yaw = HeadYaw();
            turning = false;
            transform.SetPositionAndRotation(Anchor(), Quaternion.Euler(0f, yaw, 0f));
        }

        float HeadYaw()
        {
            var f = head.forward; f.y = 0f;
            if (f.sqrMagnitude < 1e-4f)
            {
                // looking straight up/down: use the head's up vector projected instead
                f = head.up; f.y = 0f;
                if (f.sqrMagnitude < 1e-4f) return yaw;
            }
            return Quaternion.LookRotation(f, Vector3.up).eulerAngles.y;
        }

        void LateUpdate()
        {
            if (head == null) return;
            float dt = Time.unscaledDeltaTime;
            transform.position = Vector3.Lerp(transform.position, Anchor(), 1f - Mathf.Exp(-positionSpeed * dt));
            float desired = HeadYaw();
            float diff = Mathf.DeltaAngle(yaw, desired);
            if (Mathf.Abs(diff) > yawThreshold) turning = true;
            if (turning)
            {
                yaw = Mathf.LerpAngle(yaw, desired, 1f - Mathf.Exp(-yawSpeed * dt));
                if (Mathf.Abs(Mathf.DeltaAngle(yaw, desired)) < 2f) turning = false;
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
