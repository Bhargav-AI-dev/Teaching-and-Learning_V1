namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Whether the controlled quantity is inside the mission's target band at a sample.</summary>
    public enum ArBandState
    {
        None = 0,
        Below = 1,
        Inside = 2,
        Above = 3
    }
}
