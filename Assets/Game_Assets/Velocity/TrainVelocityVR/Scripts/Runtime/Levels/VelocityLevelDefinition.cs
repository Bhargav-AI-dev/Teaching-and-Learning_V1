using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Title, concept, allowed controls, objective type and the same-concept variants of one level.</summary>
    [CreateAssetMenu(menuName = "Velocity VR/Level Definition", fileName = "VelocityLevelDefinition")]
    public sealed class VelocityLevelDefinition : ScriptableObject
    {
        [Min(1)] public int levelNumber = 1;
        public string title = "LEVEL 1 \u2014 SAME DIRECTION, DIFFERENT SPEEDS";
        public string mission = "CATCH-UP TRAIN CHALLENGE";
        public string shortName = "Same Direction";
        [TextArea(2, 6)] public string briefing = "";
        [TextArea(2, 4)] public string objectiveSummary = "";
        public string successTitle = "LEVEL 1 COMPLETE";
        [TextArea(2, 6)] public string successBody = "";
        [TextArea(1, 3)] public string successReplayFormula = "";
        public VelocityObjectiveType objectiveType = VelocityObjectiveType.CatchUp;
        [Tooltip("m/s added or removed by one press of a table + / - button.")]
        [Min(0.1f)] public float speedStep = 1f;
        public VelocityControlFlags allowedControls = VelocityControlFlags.DirectionLevers | VelocityControlFlags.StartSignal;
        public Color accent = new Color(0.15f, 0.55f, 1f);
        public VelocityLevelVariant[] variants = new VelocityLevelVariant[0];
        [Min(0)] public int showcaseVariantIndex;

        public int VariantCount => variants == null ? 0 : variants.Length;
        public VelocityLevelVariant Variant(int index) { return variants[Mathf.Clamp(index, 0, variants.Length - 1)]; }

        public int[] Difficulties()
        {
            var result = new int[VariantCount];
            for (int i = 0; i < result.Length; i++) result[i] = variants[i] != null ? variants[i].difficulty : 1;
            return result;
        }
    }
}