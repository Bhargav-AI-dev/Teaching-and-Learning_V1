namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Abstract discrete commands. XR and desktop input both issue exactly these through <see cref="ArControlInputRouter"/>.</summary>
    public enum ArControlAction
    {
        None = 0,
        /// <summary>Start / confirm / continue (Space, Enter, XR primary button).</summary>
        StartConfirm = 1,
        /// <summary>Pause or resume (Escape, XR secondary button).</summary>
        PauseToggle = 2,
        /// <summary>Recentre the view to the design pose (R, console button).</summary>
        Recenter = 3,
        ToggleGraph = 4,
        OpenComfort = 5,
        /// <summary>Reset the current attempt (Shift+R, pause menu).</summary>
        ResetAttempt = 6,
        Answer1 = 7,
        Answer2 = 8,
        Answer3 = 9,
        /// <summary>Velocity dial one step up (Up arrow, mouse wheel up, right thumbstick up).</summary>
        DialUp = 10,
        /// <summary>Velocity dial one step down.</summary>
        DialDown = 11
    }
}
