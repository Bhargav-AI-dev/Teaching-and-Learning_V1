using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.Tests
{
    /// <summary>Test probe: after all LateUpdates, records how far the XR Origin is from the seat anchor and whether the
    /// tracked camera's local pose was written by anything other than tracking.</summary>
    [DefaultExecutionOrder(10000)]
    public sealed class NumRigProbe : MonoBehaviour
    {
        public Transform rig, seat, head;
        public float maxDistance;
        public int frames;
        public Vector3 headLocalAtStart;
        public float maxHeadLocalDrift;

        void Start() { if (head != null) headLocalAtStart = head.localPosition; }

        void LateUpdate()
        {
            if (rig == null || seat == null) return;
            maxDistance = Mathf.Max(maxDistance, Vector3.Distance(rig.position, seat.position));
            if (head != null) maxHeadLocalDrift = Mathf.Max(maxHeadLocalDrift, Vector3.Distance(head.localPosition, headLocalAtStart));
            frames++;
        }
    }
}