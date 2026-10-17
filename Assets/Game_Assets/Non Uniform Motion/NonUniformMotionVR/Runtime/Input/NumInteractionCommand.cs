namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Gameplay operations shared by desktop and XR input. Nothing here can change the assessed speed.</summary>
    public enum NumInteractionCommand
    {
        StartConfirm = 0,
        Pause = 1,
        Recenter = 2,
        ToggleGraph = 3,
        Answer1 = 4,
        Answer2 = 5,
        Answer3 = 6,
        Answer4 = 7,
        TagSpeedingUp = 8,
        TagSlowingDown = 9,
        TagSameSpeedTurning = 10,
        EmergencyStop = 11,
        ComfortMenu = 12
    }
}