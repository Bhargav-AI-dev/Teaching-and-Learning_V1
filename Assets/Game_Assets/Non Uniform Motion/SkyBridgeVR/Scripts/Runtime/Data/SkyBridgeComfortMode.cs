namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>How a crossing is presented. Both keep the same analytical distances and times.</summary>
    public enum SkyBridgeComfortMode
    {
        /// <summary>The player's rig glides along the lane at the prescribed speed, with a comfort vignette.</summary>
        GuidedCrossing,
        /// <summary>The player stays at the checkpoint while a marker crosses the span, then fades to the next checkpoint.</summary>
        MarkerAndFade
    }
}
