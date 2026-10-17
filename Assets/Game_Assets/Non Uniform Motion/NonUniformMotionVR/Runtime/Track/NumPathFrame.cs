using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Position and orientation of the ride path at a distance travelled.</summary>
    public struct NumPathFrame
    {
        public float distance;
        public Vector3 position;
        public Vector3 tangent;
        public Vector3 up;
        public Vector3 right;
        public float bankDegrees;
        public float curvature;
        public int sectionIndex;

        public Quaternion Rotation => Quaternion.LookRotation(tangent, up);
    }
}