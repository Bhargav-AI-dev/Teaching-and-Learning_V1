namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>What a span of the measured bridge currently shows.</summary>
    public enum SkyBridgeSpanState
    {
        /// <summary>Not used by the current level.</summary>
        Unused,
        /// <summary>A gap: glowing outline, no deck, no collider.</summary>
        Missing,
        /// <summary>The deck grows from the safe edge; the collider is still off.</summary>
        Assembling,
        /// <summary>Deck, rails and collider present.</summary>
        Intact,
        /// <summary>Broken into fragments; deck and collider gone.</summary>
        Collapsed
    }
}
