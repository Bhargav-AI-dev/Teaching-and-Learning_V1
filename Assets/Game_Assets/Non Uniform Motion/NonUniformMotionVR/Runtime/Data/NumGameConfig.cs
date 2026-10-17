using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Top-level authored configuration of the lesson.</summary>
    [CreateAssetMenu(menuName = "Teaching & Learning/Non-Uniform Motion/Game Config", fileName = "NUM_GameConfig")]
    public sealed class NumGameConfig : ScriptableObject
    {
        public NumPhysicsSettings physics;
        public List<NumLevelDefinition> levels = new List<NumLevelDefinition>();

        [Header("Final assessment (exactly three questions)")]
        public List<NumQuestionDefinition> finalQuestions = new List<NumQuestionDefinition>();

        [Header("Routing")]
        [Tooltip("Scene loaded after a 3/3 final score. Blank or missing from Build Settings = safe completion panel.")]
        public string nextTopicSceneName = "";
        public string progressKey = "TeachingAndLearning.NonUniformMotionVR.Progress.v1";

        [Header("Comfort defaults")]
        public NumVignetteLevel defaultVignette = NumVignetteLevel.Low;
        [Range(0f, 1f)] public float defaultHorizonStabilization = 0.6f;
        [Range(0f, 1f)] public float defaultAudioVolume = 0.6f;
        [Range(0f, 1f)] public float defaultHapticIntensity = 0.5f;

        public NumLevelDefinition Level(int number)
        {
            foreach (var l in levels) if (l != null && l.levelNumber == number) return l;
            return null;
        }

        public string Validate()
        {
            if (physics == null) return "missing physics settings";
            if (levels.Count != 3) return $"expected 3 levels, found {levels.Count}";
            for (int i = 1; i <= 3; i++)
            {
                var l = Level(i);
                if (l == null) return $"level {i} missing";
                string e = l.Validate();
                if (e != null) return e;
            }
            if (finalQuestions.Count != 3) return $"final assessment has {finalQuestions.Count} questions (needs exactly 3)";
            foreach (var q in finalQuestions)
            {
                string e = q.Validate();
                if (e != null) return e;
            }
            return null;
        }
    }
}