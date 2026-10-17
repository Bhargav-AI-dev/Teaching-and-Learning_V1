using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Authored text of a level plus its pool of prevalidated variants (at least three).</summary>
    [CreateAssetMenu(menuName = "Teaching & Learning/Non-Uniform Motion/Level Definition", fileName = "NUM_Level")]
    public sealed class NumLevelDefinition : ScriptableObject
    {
        [Range(1, 3)] public int levelNumber = 1;
        public string title = "LEVEL 1 - UPHILL CLIMB AND CREST";
        [TextArea] public string objective = "";
        [TextArea] public string controlsHint = "";
        [TextArea] public string predictionPrompt = "";
        public List<string> predictionChoices = new List<string>();
        public int correctPredictionIndex;
        public List<NumLevelVariant> variants = new List<NumLevelVariant>();

        public NumLevelVariant FindVariant(string id)
        {
            foreach (var v in variants) if (v != null && v.variantId == id) return v;
            return null;
        }

        public string Validate()
        {
            if (variants.Count < 3) return $"level {levelNumber} has {variants.Count} variants (needs 3)";
            if (predictionChoices.Count < 2) return $"level {levelNumber} has no prediction choices";
            if (correctPredictionIndex < 0 || correctPredictionIndex >= predictionChoices.Count) return $"level {levelNumber} prediction index out of range";
            foreach (var v in variants)
            {
                if (v == null) return $"level {levelNumber} has a missing variant";
                if (v.level != levelNumber) return $"variant {v.variantId} belongs to level {v.level}";
                string e = v.ValidateStatic();
                if (e != null) return e;
            }
            return null;
        }
    }
}