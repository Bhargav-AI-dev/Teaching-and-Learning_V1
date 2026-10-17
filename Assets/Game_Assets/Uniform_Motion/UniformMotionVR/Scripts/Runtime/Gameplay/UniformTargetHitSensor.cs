using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Marks a target collider and forwards hits to its mover.</summary>
    public sealed class UniformTargetHitSensor : MonoBehaviour
    {
        [SerializeField] internal UniformTargetMover target;
        public UniformTargetMover Target => target;
    }
}