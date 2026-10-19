using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Per-level attempt contexts. Failed retries always change layout or numbers (enforced by the station controllers).</summary>
    public sealed class EomRetryController : MonoBehaviour
    {
        public EomRetryContext level1 = new EomRetryContext { level = 1 };
        public EomRetryContext level2 = new EomRetryContext { level = 2 };
        public EomRetryContext level3 = new EomRetryContext { level = 3 };

        public EomRetryContext For(int level) { return level == 1 ? level1 : (level == 2 ? level2 : level3); }

        public void RecordAttempt(int level) { For(level).attempts++; }

        public void RecordFailure(int level, string id)
        {
            var c = For(level);
            c.failures++; c.lastFailedId = id ?? string.Empty;
        }

        public void ResetLevel(int level) { For(level).Reset(); }
    }
}