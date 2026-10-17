using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>One single-answer concept question. Wrong options name the misconception they catch.</summary>
    [CreateAssetMenu(menuName = "Uniform Motion VR/Quiz Question", fileName = "UniformQuizQuestion")]
    public sealed class UniformQuizQuestion : ScriptableObject
    {
        [TextArea] public string prompt = "";
        public string[] options = new string[3];
        public int correctIndex;
        [TextArea] public string[] misconceptions = new string[3];
    }
}