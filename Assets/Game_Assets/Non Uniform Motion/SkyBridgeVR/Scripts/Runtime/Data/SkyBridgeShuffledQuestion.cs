using System;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>A question with its options in display order. originalIndex maps a display slot back to the authoring
    /// order (0 = correct) for logging.</summary>
    public sealed class SkyBridgeShuffledQuestion
    {
        public readonly SkyBridgeQuestionDefinition question;
        public readonly string[] options;
        public readonly int[] originalIndex;
        public readonly int correctIndex;

        public SkyBridgeShuffledQuestion(SkyBridgeQuestionDefinition question, Random random)
        {
            this.question = question ?? throw new ArgumentNullException(nameof(question));
            int n = question.OptionCount;
            originalIndex = new int[n];
            for (int i = 0; i < n; i++) originalIndex[i] = i;
            for (int i = n - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (originalIndex[i], originalIndex[j]) = (originalIndex[j], originalIndex[i]);
            }
            options = new string[n];
            correctIndex = -1;
            for (int i = 0; i < n; i++)
            {
                options[i] = question.Option(originalIndex[i]);
                if (originalIndex[i] == 0) correctIndex = i;
            }
        }

        public bool IsCorrect(int displayIndex) => displayIndex == correctIndex;
    }
}
