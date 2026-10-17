using System.Collections.Generic;

namespace TeachingAndLearning.VelocityVR
{
    public enum VelocityVariantReason { FirstVisit, AfterFailure, Review }

    /// <summary>
    /// Pure variant choice: never the immediately previous variant (when another exists), unseen first, after a
    /// failure the first alternate is equal or slightly easier, and once all were seen it reshuffles.
    /// </summary>
    public static class VelocityVariantSelector
    {
        public static int Choose(int variantCount, IReadOnlyList<int> difficulties, IReadOnlyList<int> seen, int recent,
            VelocityVariantReason reason, int failedDifficulty, int showcaseIndex, System.Random rng)
        {
            if (variantCount <= 0) return -1;
            if (variantCount == 1) return 0;
            if (reason == VelocityVariantReason.FirstVisit && (seen == null || seen.Count == 0) && showcaseIndex >= 0 && showcaseIndex < variantCount)
                return showcaseIndex;

            var candidates = new List<int>(variantCount);
            for (int i = 0; i < variantCount; i++) if (i != recent) candidates.Add(i);

            var unseen = new List<int>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++) if (seen == null || !Contains(seen, candidates[i])) unseen.Add(candidates[i]);
            var pool = unseen.Count > 0 ? unseen : candidates;

            if (reason == VelocityVariantReason.AfterFailure && failedDifficulty >= 0 && difficulties != null)
            {
                int best = -1;
                for (int i = 0; i < pool.Count; i++)
                {
                    int d = Difficulty(difficulties, pool[i]);
                    if (d <= failedDifficulty && d > best) best = d;
                }
                if (best >= 0)
                {
                    var easier = new List<int>();
                    for (int i = 0; i < pool.Count; i++) if (Difficulty(difficulties, pool[i]) == best) easier.Add(pool[i]);
                    pool = easier;
                }
            }
            return pool[rng == null ? 0 : rng.Next(pool.Count)];
        }

        static int Difficulty(IReadOnlyList<int> difficulties, int index) { return index < difficulties.Count ? difficulties[index] : 1; }

        static bool Contains(IReadOnlyList<int> list, int value)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == value) return true;
            return false;
        }
    }
}