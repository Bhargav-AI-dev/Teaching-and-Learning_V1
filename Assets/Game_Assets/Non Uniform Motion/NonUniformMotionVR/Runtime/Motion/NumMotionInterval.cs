namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>A stretch of the recorded ride with one speed trend and one direction state.</summary>
    public struct NumMotionInterval
    {
        public float startTime;
        public float endTime;
        public float startSpeed;
        public float endSpeed;
        public NumSpeedTrend trend;
        public bool directionChanging;
        public string sectionId;

        public float Duration => endTime - startTime;
        /// <summary>Velocity is a vector: it changes when speed changes, direction changes, or both.</summary>
        public bool VelocityChanging => trend != NumSpeedTrend.Constant || directionChanging;
    }
}