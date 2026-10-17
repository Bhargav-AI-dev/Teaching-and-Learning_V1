using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Turns a world card to face the viewer around the vertical axis only (no roll, no pitch snapping).</summary>
    public sealed class NumWorldBillboard : MonoBehaviour
    {
        public Transform viewer;
        public bool yawOnly = true;
        [Tooltip("Degrees per second; 0 = instant.")]
        public float turnSpeed = 0f;

        void LateUpdate()
        {
            var v = viewer;
            if (v == null) { var c = Camera.main; if (c == null) return; v = c.transform; }
            Vector3 d = transform.position - v.position;
            if (yawOnly) d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) return;
            var target = Quaternion.LookRotation(d.normalized, Vector3.up);
            transform.rotation = turnSpeed > 0f ? Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime) : target;
        }
    }
}