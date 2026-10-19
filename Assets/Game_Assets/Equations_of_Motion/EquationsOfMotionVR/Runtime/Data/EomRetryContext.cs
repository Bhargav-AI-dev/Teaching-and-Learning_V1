using System;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Attempt bookkeeping for one level: how many scored attempts, the last failed item and the hint depth reached.</summary>
    [Serializable]
    public sealed class EomRetryContext
    {
        public int level;
        public int attempts;
        public int failures;
        public string lastFailedId = string.Empty;
        public int hintLevel;

        public void Reset() { attempts = 0; failures = 0; lastFailedId = string.Empty; hintLevel = 0; }
    }
}