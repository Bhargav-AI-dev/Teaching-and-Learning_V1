namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Semantic inputs, whatever device produced them. World UI buttons call the flow directly; these are
    /// the hardware shortcuts (controller buttons, keyboard).</summary>
    public enum SkyBridgeCommand
    {
        Confirm,
        Back,
        Pause,
        Decimal,
        Delete,
        Digit0, Digit1, Digit2, Digit3, Digit4, Digit5, Digit6, Digit7, Digit8, Digit9,
        /// <summary>Thumbstick up/left or arrow up/left: the option above.</summary>
        Previous,
        /// <summary>Thumbstick down/right or arrow down/right: the option below.</summary>
        Next
    }
}
