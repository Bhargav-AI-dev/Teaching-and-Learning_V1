using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Picks the next prevalidated variant: never the one just played/failed, unseen ones first, reshuffles after
    /// all are used while still excluding the most recent. Remembers the last variant per level across scene reloads
    /// (through the progress object). Deterministic with a seed.
    /// </summary>
    public sealed class NumVariantSelector : MonoBehaviour
    {
        System.Random rng = new System.Random();

        public void SetSeed(int seed) { rng = new System.Random(seed); }

        public static string Pick(IList<string> all, ICollection<string> used, string mostRecent, System.Random rng)
        {
            if (all == null || all.Count == 0) return null;
            if (all.Count == 1) return all[0];
            var candidates = new List<string>();
            foreach (var id in all) if (id != mostRecent && (used == null || !used.Contains(id))) candidates.Add(id);
            if (candidates.Count == 0)
            {
                // exhausted: reshuffle everything except the most recent
                used?.Clear();
                foreach (var id in all) if (id != mostRecent) candidates.Add(id);
            }
            return candidates[rng.Next(candidates.Count)];
        }

        /// <summary>Chooses a variant for the level, records it as used and active.</summary>
        public NumLevelVariant Select(NumLevelDefinition level, NumSessionProgress progress)
        {
            var ids = new List<string>();
            foreach (var v in level.variants) if (v != null) ids.Add(v.variantId);
            var used = new HashSet<string>();
            foreach (var id in progress.usedVariantIds) if (ids.Contains(id)) used.Add(id);
            string recent = progress.LastVariant(level.levelNumber);
            string pick = Pick(ids, used, recent, rng);
            if (used.Count == 0) progress.usedVariantIds.RemoveAll(ids.Contains);
            if (!progress.usedVariantIds.Contains(pick)) progress.usedVariantIds.Add(pick);
            progress.SetLastVariant(level.levelNumber, pick);
            progress.activeVariantId = pick;
            return level.FindVariant(pick);
        }

        /// <summary>The first attempt of a level uses the canonical (first) variant unless it was the last one played.</summary>
        public NumLevelVariant SelectFirst(NumLevelDefinition level, NumSessionProgress progress)
        {
            var first = level.variants.Count > 0 ? level.variants[0] : null;
            if (first == null) return null;
            if (progress.LastVariant(level.levelNumber) == first.variantId) return Select(level, progress);
            if (!progress.usedVariantIds.Contains(first.variantId)) progress.usedVariantIds.Add(first.variantId);
            progress.SetLastVariant(level.levelNumber, first.variantId);
            progress.activeVariantId = first.variantId;
            return first;
        }
    }
}