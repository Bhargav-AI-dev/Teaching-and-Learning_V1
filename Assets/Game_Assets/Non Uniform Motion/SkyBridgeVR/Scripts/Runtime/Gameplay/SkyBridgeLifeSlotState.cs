namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>A recovery heart: Locked until its concept question is answered; Earned (usable once); Spent; or
    /// Unavailable after a wrong answer (for the rest of the level session).</summary>
    public enum SkyBridgeLifeSlotState
    {
        Locked,
        Earned,
        Spent,
        Unavailable
    }
}
