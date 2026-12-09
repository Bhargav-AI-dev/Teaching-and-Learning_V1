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
        readonly List<UniformMotionChallengeVariant>[] planned = new List<UniformMotionChallengeVariant>[3];

        public void Initialize(int seed) { rng = new System.Random(seed == 0 ? System.Environment.TickCount : seed); }

        /// <summary>A student's planned challenges for a level, played in order (unseen first); null = the curated deck.</summary>
        public void SetPlanned(UniformMotionLevelId level, List<UniformMotionChallengeVariant> variants)
        {
            planned[(int)level] = variants != null && variants.Count > 0 ? variants : null;
        }

        public bool HasPlan(UniformMotionLevelId level) { return planned[(int)level] != null; }

        public UniformMotionChallengeVariant Next(UniformMotionLevelDefinition level, UniformMotionSessionProgress progress)
        {
            if (level == null) return null;
            int li = (int)level.id;
            var list = planned[li] ?? level.variants;
            if (list.Count == 0) return null;
            idBuffer.Clear();
            for (int i = 0; i < list.Count; i++) idBuffer.Add(list[i] != null ? list[i].id : "");
            var seen = progress.seenVariants[li];
            int index = planned[li] != null ? FirstUnseen(idBuffer, seen, progress.lastVariant[li]) : -1;
            bool reshuffled = false;
            if (index < 0) index = PickIndex(idBuffer, seen, progress.lastVariant[li], rng, out reshuffled);
            if (reshuffled) seen.Clear();
            var chosen = list[index];
            progress.RecordVariant(level.id, chosen.id);
            return chosen;
        }

        /// <summary>Planned order: the first challenge not played yet (and not the previous one), or -1.</summary>
        public static int FirstUnseen(IReadOnlyList<string> ids, ICollection<string> seen, string lastId)
        {
            for (int i = 0; i < ids.Count; i++) if (ids[i] != lastId && !seen.Contains(ids[i])) return i;
            return -1;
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