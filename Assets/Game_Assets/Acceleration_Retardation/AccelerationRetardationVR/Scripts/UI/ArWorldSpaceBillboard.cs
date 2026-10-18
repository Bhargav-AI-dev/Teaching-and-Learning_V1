using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Turns a far board toward the learner's seat about the vertical axis only (never rolls or pitches the board).</summary>
    [DefaultExecutionOrder(200)]
    public sealed class ArWorldSpaceBillboard : MonoBehaviour
    {
        public Transform target;
        /// <summary>Also pitch toward the target (near boards that sit well above or below the eye). Never rolls.</summary>
        public bool facePitch;
        /// <summary>How far the board turns toward the target (1 = fully; less keeps near boards easier to read on a flat screen).</summary>
        [Range(0f, 1f)] public float faceBlend = 1f;
        /// <summary>Extra yaw offset in degrees (boards can be angled slightly inward).</summary>
        public float yawOffset;
        public bool continuous;

        void OnEnable() { Face(); }

        void LateUpdate() { if (continuous) Face(); }

        public void Face()
        {
            if (target == null) return;
            Vector3 d = target.position - transform.position;
            if (!facePitch) d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) return;
            // the board's readable side faces -Z, so look away from the target
            Quaternion full = Quaternion.LookRotation(-d.normalized, Vector3.up) * Quaternion.Euler(0f, yawOffset, 0f);
            Transform parent = transform.parent;
            Quaternion rest = parent != null ? parent.rotation : Quaternion.identity;
            transform.rotation = faceBlend >= 0.999f ? full : Quaternion.Slerp(rest, full, faceBlend);
        }
    }
}
