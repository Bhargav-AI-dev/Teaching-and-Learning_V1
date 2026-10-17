using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Walks the player rig over the flat ground in the direction the head is looking (VR left stick or WASD).
    /// Height never changes; the area is clamped so the player cannot walk off the world.
    /// </summary>
    public sealed class VelocityPlayerMover : MonoBehaviour
    {
        [SerializeField] Transform rig;
        [SerializeField] Transform head;
        [SerializeField, Min(0.1f)] float walkSpeed = 4f;
        [SerializeField, Min(1f)] float runMultiplier = 3f;
        [SerializeField] Vector2 boundsX = new Vector2(-420f, 420f);
        [SerializeField] Vector2 boundsZ = new Vector2(-420f, 420f);
        [SerializeField, Range(0f, 0.5f)] float deadZone = 0.15f;

        public Transform Rig => rig;

        public void Configure(Transform rigTransform, Transform headTransform) { rig = rigTransform; head = headTransform; }

        /// <summary>Limits walking to an area (e.g. the operator platform).</summary>
        public void SetBounds(Vector2 xRange, Vector2 zRange) { boundsX = xRange; boundsZ = zRange; }

        public void Move(Vector2 axis, bool run, float dt)
        {
            if (rig == null || head == null || axis.magnitude < deadZone || dt <= 0f) return;
            Vector3 forward = head.forward; forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f) forward = rig.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 delta = (forward * axis.y + right * axis.x) * walkSpeed * (run ? runMultiplier : 1f) * dt;
            Vector3 p = rig.position + delta;
            p.x = Mathf.Clamp(p.x, boundsX.x, boundsX.y);
            p.z = Mathf.Clamp(p.z, boundsZ.x, boundsZ.y);
            p.y = rig.position.y;
            rig.position = p;
        }
    }
}