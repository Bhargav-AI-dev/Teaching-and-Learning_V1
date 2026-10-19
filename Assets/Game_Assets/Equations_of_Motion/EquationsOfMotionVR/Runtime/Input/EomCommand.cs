namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Device-independent commands. XR buttons and keyboard keys both raise these, so both modes share one logic path.</summary>
    public enum EomCommand
    {
        PauseToggle, Recenter, Recover, Hint, Confirm,
        Digit, Minus, Decimal, Backspace, Clear, Submit,
        Choice
    }
}