using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Chooses the next variant for a level from the session history: unseen first, never an immediate
    /// repeat after a failure or an assessment review.</summary>
    public sealed class VelocityAdaptiveVariantManager : MonoBehaviour
    {
        [SerializeField] int randomSeed;
        System.Random rng;
        readonly bool[] planned = new bool[VelocitySessionProgress.LevelCount];

        /// <summary>A student's plan orders the level's variants: they are played in order (unseen first), never at random.</summary>
        public void SetPlanned(int level, bool inOrder) { if (level >= 0 && level < planned.Length) planned[level] = inOrder; }
        public bool IsPlanned(int level) { return level >= 0 && level < planned.Length && planned[level]; }

        public void Initialize(int seed)
        {
            randomSeed = seed;
            rng = seed == 0 ? new System.Random() : new System.Random(seed);
        }

        public int SelectVariant(VelocityLevelDefinition definition, int level, VelocitySessionProgress progress, VelocityVariantReason reason)
        {
            if (rng == null) Initialize(randomSeed);
            var history = progress.History(level);
            if (IsPlanned(level))
            {
                int pick = PlannedNext(definition.VariantCount, history);
                progress.MarkVariantUsed(level, pick);
                return pick;
            }
            int failedDifficulty = -1;
            if (reason == VelocityVariantReason.AfterFailure && history.recentVariant >= 0 && history.recentVariant < definition.VariantCount)
                failedDifficulty = definition.Variant(history.recentVariant).difficulty;
            int index = VelocityVariantSelector.Choose(definition.VariantCount, definition.Difficulties(), history.seenVariants,
                history.recentVariant, reason, failedDifficulty, definition.showcaseVariantIndex, rng);
            progress.MarkVariantUsed(level, index);
            return index;
        }

        /// <summary>Planned order: the first unseen variant (never the one just played), then round again from after it.</summary>
        public static int PlannedNext(int count, VelocityLevelHistory history)
        {
            if (count <= 0) return -1;
            for (int i = 0; i < count; i++)
                if (i != history.recentVariant && !history.seenVariants.Contains(i)) return i;
            return count == 1 ? 0 : (history.recentVariant + 1 + count) % count;
        }
    }
}