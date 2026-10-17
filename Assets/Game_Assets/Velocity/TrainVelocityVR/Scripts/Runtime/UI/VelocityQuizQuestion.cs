using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>One assessment question with three choices and the correct choice index.</summary>
    [CreateAssetMenu(menuName = "Velocity VR/Quiz Question", fileName = "VelocityQuizQuestion")]
    public sealed class VelocityQuizQuestion : ScriptableObject
    {
        [TextArea(2, 4)] public string prompt = "";
        public string[] choices = { "", "", "" };
        [Range(0, 2)] public int correctIndex;
        [TextArea(1, 3)] public string explanation = "";

        public string ChoiceLabel(int i) { return (char)('A' + i) + ". " + choices[i]; }
    }
}