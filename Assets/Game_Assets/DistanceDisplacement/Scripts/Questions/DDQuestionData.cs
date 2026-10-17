using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>One multiple-choice question. Exactly one option is correct, and every option has its own explanation.</summary>
    [CreateAssetMenu(menuName = "Distance And Displacement/Question", fileName = "Q_New")]
    public sealed class DDQuestionData : ScriptableObject
    {
        public string questionId;
        [TextArea] public string prompt;
        public string[] options = new string[0];
        public int correctIndex;
        public int points = 100;
        [Tooltip("Shown after the answer; one per option. Never just 'Wrong'.")]
        [TextArea] public string[] explanations = new string[0];

        public bool IsCorrect(int choice) => choice == correctIndex;

        public string Explain(int choice)
        {
            if (explanations != null && choice >= 0 && choice < explanations.Length && !string.IsNullOrEmpty(explanations[choice])) return explanations[choice];
            return IsCorrect(choice) ? "Correct!" : "The answer is " + options[correctIndex] + ".";
        }

        /// <summary>Validation: a usable question has 2-4 distinct options and one correct index.</summary>
        public string Problem()
        {
            if (string.IsNullOrEmpty(prompt)) return "no prompt";
            if (options == null || options.Length < 2 || options.Length > 4) return "needs 2-4 options";
            if (correctIndex < 0 || correctIndex >= options.Length) return "correct index out of range";
            for (int i = 0; i < options.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(options[i])) return "empty option " + i;
                for (int j = i + 1; j < options.Length; j++)
                    if (options[i] == options[j]) return "duplicate option '" + options[i] + "'";
            }
            if (explanations == null || explanations.Length != options.Length) return "needs one explanation per option";
            return null;
        }
    }
}
