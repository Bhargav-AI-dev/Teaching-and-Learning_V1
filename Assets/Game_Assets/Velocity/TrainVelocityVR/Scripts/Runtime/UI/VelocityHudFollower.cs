using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Keeps a panel group in the same place relative to the player as it was designed (relative to a design eye
    /// facing +Z), smoothly turning with the head's yaw. Used for the console tablet, boards and popups so they
    /// stay with the player while walking. It only moves its own transform.
    /// </summary>
    public sealed class VelocityHudFollower : MonoBehaviour
    {
        [SerializeField] Transform head;
        [SerializeField] Vector3 designEye = new Vector3(0f, 5.6f, -15f);
        [SerializeField, Min(0.01f)] float turnSmoothing = 0.35f;
        [SerializeField, Min(0.01f)] float moveSmoothing = 0.12f;

        Vector3 relativePosition;
        Quaternion relativeRotation;
        float yaw, yawVelocity;
        Vector3 anchor, anchorVelocity;
        bool captured, placed;

        public void Configure(Transform headTransform, Vector3 eye) { head = headTransform; designEye = eye; }

        void Capture()
        {
            if (captured) return;
            captured = true;
            relativePosition = transform.position - designEye;
            relativeRotation = transform.rotation;
        }

        void Awake() { Capture(); }

        void OnEnable() { placed = false; }

        void LateUpdate()
        {
            if (head == null) return;
            Capture();
            Vector3 f = head.forward; f.y = 0f;
            float targetYaw = f.sqrMagnitude > 1e-4f ? Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg : yaw;
            float dt = Time.unscaledDeltaTime;
            if (!placed)
            {
                yaw = targetYaw;
                anchor = head.position;
                placed = true;
            }
            else
            {
                yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawVelocity, turnSmoothing, Mathf.Infinity, dt);
                anchor = Vector3.SmoothDamp(anchor, head.position, ref anchorVelocity, moveSmoothing, Mathf.Infinity, dt);
            }
            var turn = Quaternion.Euler(0f, yaw, 0f);
            transform.SetPositionAndRotation(anchor + turn * relativePosition, turn * relativeRotation);
        }
    }
}