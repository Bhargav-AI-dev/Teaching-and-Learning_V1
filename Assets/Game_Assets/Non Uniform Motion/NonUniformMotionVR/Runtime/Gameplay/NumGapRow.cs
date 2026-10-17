using System;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>One measured gap between two consecutive gates (equal distance) or time markers (equal time).</summary>
    [Serializable]
    public struct NumGapRow
    {
        public int index;
        public float startDistance, endDistance;
        public float startTime, endTime;
        public float startSpeed, endSpeed;
        public string sectionId;

        public float DeltaDistance => endDistance - startDistance;
        public float DeltaTime => endTime - startTime;
        /// <summary>Average speed over the gap = distance / time (an average, not an instantaneous reading).</summary>
        public float AverageSpeed => DeltaTime > 1e-4f ? DeltaDistance / DeltaTime : 0f;
    }
}