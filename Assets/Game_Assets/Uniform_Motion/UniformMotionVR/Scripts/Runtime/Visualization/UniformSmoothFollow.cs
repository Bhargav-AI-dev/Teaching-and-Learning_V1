using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Presentation only: makes hand/controller visuals (and the pointer ray origin) follow the raw tracked
    /// pose with frame-rate-independent exponential smoothing, removing tracking jitter without noticeable lag.
    /// Large jumps (re-centring, tracking loss) snap immediately.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class UniformSmoothFollow : MonoBehaviour
    {
        [SerializeField] internal Transform target;
        [SerializeField, Range(1f, 60f)] internal float positionSharpness = 22f;
        [SerializeField, Range(1f, 60f)] internal float rotationSharpness = 18f;
        [SerializeField] internal float snapDistance = 0.5f;

        public Transform Target { get => target; set => target = value; }

        void OnEnable() { Snap(); }

        public void Snap()
        {
            if (target != null) transform.SetPositionAndRotation(target.position, target.rotation);
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.unscaledDeltaTime;
            if (Vector3.Distance(transform.position, target.position) > snapDistance) { Snap(); return; }
            float kp = 1f - Mathf.Exp(-positionSharpness * dt);
            float kr = 1f - Mathf.Exp(-rotationSharpness * dt);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, target.position, kp), Quaternion.Slerp(transform.rotation, target.rotation, kr));
        }
    }
}