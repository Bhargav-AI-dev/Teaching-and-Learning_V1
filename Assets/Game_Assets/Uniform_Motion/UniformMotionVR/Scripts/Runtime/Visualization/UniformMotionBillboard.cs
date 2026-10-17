using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Turns a label to face the viewer about the vertical axis only (presentation, no physics).</summary>
    public sealed class UniformMotionBillboard : MonoBehaviour
    {
        [SerializeField] internal Transform viewer;

        public void SetViewer(Transform t) { viewer = t; }

        void LateUpdate()
        {
            if (viewer == null) return;
            Vector3 d = transform.position - viewer.position;
            d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d, Vector3.up);
        }
    }
}