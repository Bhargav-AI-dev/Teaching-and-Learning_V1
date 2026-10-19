using System;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Shown by the LEVEL COMPLETE popup: what was learned and the evidence for it.</summary>
    [Serializable]
    public sealed class EomLevelResult
    {
        public int level;
        public bool success;
        public string title = string.Empty;
        public string concept = string.Empty;
        public string evidence = string.Empty;
    }
}