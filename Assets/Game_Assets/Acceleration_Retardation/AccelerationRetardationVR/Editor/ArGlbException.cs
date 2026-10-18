using System;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>Thrown when the GLB data is malformed or uses a feature the narrow converter deliberately does not support.</summary>
    public sealed class ArGlbException : Exception
    {
        public ArGlbException(string message) : base(message) { }
    }
}
