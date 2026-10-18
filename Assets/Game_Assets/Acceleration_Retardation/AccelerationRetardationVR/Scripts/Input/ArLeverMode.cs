namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>How a lever's travel maps to its value.</summary>
    public enum ArLeverMode
    {
        /// <summary>0 at the rest end of the arc to 1 at the pulled end (launch throttle in Level 1, brake in Level 3).</summary>
        Unidirectional = 0,
        /// <summary>Centre detent = 0; pulling gives +1, pushing gives -1 (Level 2 throttle with fine retardation trim).</summary>
        Bidirectional = 1
    }
}
