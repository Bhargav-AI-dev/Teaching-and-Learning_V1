using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>
    /// Shuffled deck of curated variants per level: unseen variants first, never the immediately previous one, and
    /// after the set is exhausted it reshuffles while still excluding the last id.
    /// </summary>
    public sealed class UniformMotionVariantDeck : MonoBehaviour
    {
        System.Random rng = new System.Random(1);
        readonly List<string> idBuffer = new List<string>(16);

        public void Initialize(int seed) { rng = new System.Random(seed == 0 ? System.Environment.TickCount : seed); }

        public UniformMotionChallengeVariant Next(UniformMotionLevelDefinition level, UniformMotionSessionProgress progress)
        {
            if (level == null || level.variants.Count == 0) return null;
            int li = (int)level.id;
            idBuffer.Clear();
            for (int i = 0; i < level.variants.Count; i++) idBuffer.Add(level.variants[i] != null ? level.variants[i].id : "");
            var seen = progress.seenVariants[li];
            int index = PickIndex(idBuffer, seen, progress.lastVariant[li], rng, out bool reshuffled);
            if (reshuffled) seen.Clear();
            var chosen = level.variants[index];
            progress.RecordVariant(level.id, chosen.id);
            return chosen;
        }

        /// <summary>Pure selection rule (tested in EditMode).</summary>
        public static int PickIndex(IReadOnlyList<string> ids, ICollection<string> seen, string lastId, System.Random random, out bool reshuffled)
        {
            reshuffled = false;
            if (ids.Count == 1) return 0;
            var candidates = new List<int>(ids.Count);
            for (int i = 0; i < ids.Count; i++) if (ids[i] != lastId && !seen.Contains(ids[i])) candidates.Add(i);
            if (candidates.Count == 0)
            {
                reshuffled = true;
                for (int i = 0; i < ids.Count; i++) if (ids[i] != lastId) candidates.Add(i);
            }
            return candidates[random.Next(candidates.Count)];
        }
    }
}