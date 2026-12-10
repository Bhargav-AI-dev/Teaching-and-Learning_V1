namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>A clock set by hand, for deterministic tests and the evidence replay.</summary>
    public sealed class SkyBridgeManualClock : ISkyBridgeClock
    {
        public double Time { get; set; }
        public bool Running { get; set; }

        public void Advance(double dt) { if (dt > 0) Time += dt; }
    }
}
