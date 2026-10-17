using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>
    /// Keeps the lesson panels in front of the learner, facing them squarely (yaw and pitch), following the head
    /// only loosely so it is comfortable in VR and the text is never seen at a slant.
    /// </summary>
    public sealed class DDLazyFollow : MonoBehaviour
    {
        public Transform head;
        public float distance = 1.2f;
        public float heightOffset = -0.05f;
        public float maxPitch = 35f;
        public float angleThreshold = 20f;
        public float moveThreshold = 0.4f;
        public float smoothing = 3f;
        public bool frozen;
        bool moving;

        public void Snap()
        {
            if (head == null) return;
            Compute(out var pos, out var rot);
            transform.SetPositionAndRotation(pos, rot);
        }

        void Compute(out Vector3 position, out Quaternion rotation)
        {
            var e = head.rotation.eulerAngles;
            float pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, e.x), -maxPitch, maxPitch);
            rotation = Quaternion.Euler(pitch, e.y, 0f);
            position = head.position + rotation * Vector3.forward * distance + Vector3.up * heightOffset;
        }

        void Start() { Snap(); }

        void LateUpdate()
        {
            if (head == null || frozen) return;
            Compute(out var pos, out var rot);
            float angle = Quaternion.Angle(transform.rotation, rot);
            float dist = (pos - transform.position).magnitude;
            if (angle > angleThreshold || dist > moveThreshold) moving = true;
            if (!moving) return;
            float k = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, pos, k);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, k);
            if (angle < 1.5f && dist < 0.02f) moving = false;
        }
    }
}
