namespace TeachingAndLearning.VelocityVR.Tests
{
    /// <summary>One frame of learner input, as produced by the test autopilot.</summary>
    public struct VelocityCommand
    {
        public float throttle;
        public bool selectA, selectB, reverse, confirm, emergencyBrake, pause, walkForward;
        public bool AnyDiscrete => selectA || selectB || reverse || confirm || emergencyBrake || pause;
    }
}