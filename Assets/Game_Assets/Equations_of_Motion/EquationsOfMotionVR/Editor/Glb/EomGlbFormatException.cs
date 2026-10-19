using System;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Malformed GLB data, or a feature the explicit converter refuses to guess about (for example an unsupported required extension).</summary>
    public sealed class EomGlbFormatException : Exception
    {
        public EomGlbFormatException(string message) : base(message) { }
    }
}