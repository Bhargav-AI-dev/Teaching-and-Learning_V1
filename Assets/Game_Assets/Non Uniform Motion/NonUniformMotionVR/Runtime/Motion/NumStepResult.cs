namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Breakdown of one fixed step (all accelerations in m/s^2 along the tangent).</summary>
    public struct NumStepResult
    {
        public NumMotionState state;
        public float gravityAlongTrack;
        public float resistance;
        public float drive;
        public float brake;
        public bool safetyMinimumApplied;
    }
}