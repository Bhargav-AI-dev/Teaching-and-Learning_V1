namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Holds the learner's prediction; correctness is not revealed until the evidence review.</summary>
    public sealed class NumPredictionTask
    {
        public NumQuestionDefinition Question { get; }
        public int Selected { get; private set; } = -1;
        public bool HasAnswer => Selected >= 0;
        public bool IsCorrect => HasAnswer && Selected < Question.choices.Count && Question.choices[Selected].correct;
        public string SelectedText => HasAnswer ? Question.choices[Selected].text : "(no prediction)";

        public NumPredictionTask(NumQuestionDefinition q) { Question = q; }

        public void Record(int index)
        {
            if (index < 0 || index >= Question.choices.Count) return;
            Selected = index;
        }
    }
}