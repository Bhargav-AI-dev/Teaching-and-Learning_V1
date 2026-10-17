using System;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>One recorded instant of the ride. Every number the learner sees (dashboard, graph, cards, questions,
    /// feedback) is read from these samples, never from authored text.</summary>
    [Serializable]
    public struct NumMotionSample
    {
        public float time;
        public float distance;
        public Vector3 position;
        public float speed;
        public float longitudinalAcceleration;
        public Vector3 velocity;
        public Vector3 tangent;
        public string sectionId;
        public string variantId;

        /// <summary>Heading of the velocity in the horizontal plane, degrees clockwise from +Z.</summary>
        public float HeadingDegrees => Mathf.Atan2(tangent.x, tangent.z) * Mathf.Rad2Deg;

        public override string ToString()
        {
            return $"t={time:0.00}s d={distance:0.00}m v={speed:0.00}m/s a={longitudinalAcceleration:0.00}m/s2 [{sectionId}]";
        }
    }
}