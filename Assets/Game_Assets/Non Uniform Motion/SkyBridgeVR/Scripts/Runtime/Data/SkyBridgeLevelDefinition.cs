using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>A level's fixed targets (distance, time, repairs), its teaching text and its curated variants.</summary>
    [CreateAssetMenu(menuName = "Sky Bridge/Level", fileName = "SkyBridgeLevel")]
    public sealed class SkyBridgeLevelDefinition : ScriptableObject
    {
        public int levelNumber = 1;
        public string title = "First Crossing";
        public float targetDistance = 10f;
        public float targetTime = 15f;
        public int fixCount = 2;
        public int existingCount = 1;
        [TextArea] public string objective = "";
        [TextArea] public string learningGoal = "";
        [TextArea] public string completionExplanation = "";
        [TextArea] public string equalDistanceNote = "";
        [Tooltip("Distance used by the equal-distance card: the same length at the slowest and fastest interval speeds.")]
        public float comparisonDistance = 1f;
        [TextArea] public string uniformStretchNote = "";
        [Tooltip("Non-assessed worked example shown on the Help panel.")]
        [TextArea] public string workedExample = "";
        [Tooltip("The plan's focus line for this level.")]
        [TextArea] public string focusTip = "";
        public SkyBridgeVariantDefinition[] variants = new SkyBridgeVariantDefinition[0];
        [Tooltip("Recovery questions preferred in this level (ids), used before the rest of the bank.")]
        public string[] preferredRecoveryQuestions = new string[0];

        public int SpanCount => fixCount + existingCount;

        public SkyBridgeVariantDefinition Variant(string id)
        {
            foreach (var v in variants) if (v != null && v.variantId == id) return v;
            return null;
        }
    }
}
