namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>The lesson's logical motion clock: seconds of measured motion only (no repair, feedback, fall or pause time).</summary>
    public interface ISkyBridgeClock
    {
        double Time { get; }
        bool Running { get; }
    }
}
