using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Chooses the next variant for a level from the session history: unseen first, never an immediate
    /// repeat after a failure or an assessment review.</summary>
    public sealed class VelocityAdaptiveVariantManager : MonoBehaviour
    {
        [SerializeField] int randomSeed;
        System.Random rng;

        public void Initialize(int seed)
        {
            randomSeed = seed;
            rng = seed == 0 ? new System.Random() : new System.Random(seed);
        }

        public int SelectVariant(VelocityLevelDefinition definition, int level, VelocitySessionProgress progress, VelocityVariantReason reason)
        {
            if (rng == null) Initialize(randomSeed);
            var history = progress.History(level);
            int failedDifficulty = -1;
            if (reason == VelocityVariantReason.AfterFailure && history.recentVariant >= 0 && history.recentVariant < definition.VariantCount)
                failedDifficulty = definition.Variant(history.recentVariant).difficulty;
            int index = VelocityVariantSelector.Choose(definition.VariantCount, definition.Difficulties(), history.seenVariants,
                history.recentVariant, reason, failedDifficulty, definition.showcaseVariantIndex, rng);
            progress.MarkVariantUsed(level, index);
            return index;
        }
    }
}