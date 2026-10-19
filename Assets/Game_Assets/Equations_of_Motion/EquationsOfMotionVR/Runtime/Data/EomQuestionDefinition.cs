using System;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>A final-assessment multiple-choice question. Choices are shuffled at display time; correctness follows <see cref="correctIndex"/>.</summary>
    [Serializable]
    public sealed class EomQuestionDefinition
    {
        public string id = string.Empty;
        public EomEquationId family;
        public string prompt = string.Empty;
        public string[] choices = new string[0];
        public int correctIndex;
        public string explanation = string.Empty;
    }
}