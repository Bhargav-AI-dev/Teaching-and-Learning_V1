using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// What the lesson remembers while it runs: the current level, completed levels, attempts and restarts, one
    /// variant deck per level (kept across retries, restarts and remediation), the current level session's hearts,
    /// comfort choices and a summary of the evidence of each completed level.
    /// </summary>
    public sealed class SkyBridgeSessionProgress
    {
        public const int LevelCount = 3;

        public readonly SkyBridgeLifeController lives = new SkyBridgeLifeController();
        public readonly bool[] completed = new bool[LevelCount];
        public readonly int[] attempts = new int[LevelCount];
        public readonly int[] restarts = new int[LevelCount];
        public readonly int[] livesSpent = new int[LevelCount];
        public readonly string[] evidenceSummary = new string[LevelCount];
        public readonly SkyBridgeVariantDeck[] decks = new SkyBridgeVariantDeck[LevelCount];
        public readonly List<int> quizScores = new List<int>();

        public int LevelIndex { get; private set; }
        public int AttemptId { get; private set; }
        public SkyBridgeComfortMode comfortMode;
        public bool fallEffect;
        public bool haptics = true;

        public SkyBridgeSessionProgress(IList<SkyBridgeLevelDefinition> levels, int seed)
        {
            for (int i = 0; i < LevelCount; i++)
            {
                var ids = new List<string>();
                if (levels != null && i < levels.Count && levels[i] != null)
                    foreach (var v in levels[i].variants) if (v != null) ids.Add(v.variantId);
                if (ids.Count > 0) decks[i] = new SkyBridgeVariantDeck(ids, seed + 7919 * (i + 1));
            }
        }

        /// <summary>A new level session: both hearts locked again.</summary>
        public void StartLevelSession(int level)
        {
            LevelIndex = level;
            lives.NewSession();
        }

        /// <summary>A new attempt id (each variant reset): late events from an older attempt are ignored.</summary>
        public int NextAttempt()
        {
            attempts[LevelIndex]++;
            return ++AttemptId;
        }

        /// <summary>The final-check route: completion of the levels to repeat is cleared.</summary>
        public void ResetFrom(int level)
        {
            for (int i = level; i < LevelCount; i++) { completed[i] = false; evidenceSummary[i] = null; }
        }
    }
}
