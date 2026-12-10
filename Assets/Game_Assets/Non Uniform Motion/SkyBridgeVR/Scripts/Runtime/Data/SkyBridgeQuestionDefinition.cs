using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>A single-answer concept question: one correct answer, two distractors, one-sentence feedback.</summary>
    [CreateAssetMenu(menuName = "Sky Bridge/Question", fileName = "SkyBridgeQuestion")]
    public sealed class SkyBridgeQuestionDefinition : ScriptableObject
    {
        public string questionId = "R1";
        public string concept = "non_uniform_motion";
        [TextArea] public string prompt = "";
        public string correctAnswer = "";
        public string[] distractors = new string[2];
        [TextArea] public string feedback = "";

        /// <summary>Options in authoring order: 0 is correct, then the distractors.</summary>
        public string Option(int original) => original == 0 ? correctAnswer : distractors[original - 1];

        public int OptionCount => 1 + (distractors != null ? distractors.Length : 0);
    }
}
