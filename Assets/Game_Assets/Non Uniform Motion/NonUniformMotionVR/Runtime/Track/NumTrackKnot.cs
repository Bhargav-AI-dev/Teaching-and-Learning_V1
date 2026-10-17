using System;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Control point of the ride centreline (rail-top centre, metres, world space of the course root).</summary>
    [Serializable]
    public struct NumTrackKnot
    {
        public string name;
        public Vector3 position;
        [Tooltip("Extra roll added to the automatic banking, degrees (positive leans into a right turn).")]
        public float extraBankDegrees;

        public NumTrackKnot(string name, Vector3 position, float extraBankDegrees = 0f)
        {
            this.name = name;
            this.position = position;
            this.extraBankDegrees = extraBankDegrees;
        }
    }
}