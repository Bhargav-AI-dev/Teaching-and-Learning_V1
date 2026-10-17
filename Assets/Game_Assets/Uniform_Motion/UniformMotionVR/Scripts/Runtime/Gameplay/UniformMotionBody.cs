using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Kinematic body whose position is always computed from its segment and the shared clock time
    /// (never accumulated from frame deltas).</summary>
    public sealed class UniformMotionBody : MonoBehaviour
    {
        UniformMotionSegment segment;
        bool active;

        public bool IsActive => active;
        public UniformMotionSegment Segment => segment;

        public void Begin(UniformMotionSegment s)
        {
            segment = s;
            active = true;
            transform.position = s.Origin;
        }

        public void Halt() { active = false; }

        /// <summary>Places the body at rest (only used between runs).</summary>
        public void Place(Vector3 position)
        {
            active = false;
            transform.position = position;
        }

        public void ApplyTime(float time)
        {
            if (active) transform.position = segment.Evaluate(time);
        }
    }
}