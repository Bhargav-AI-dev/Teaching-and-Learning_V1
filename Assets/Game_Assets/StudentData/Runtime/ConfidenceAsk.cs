using UnityEngine;

namespace TeachingAndLearning.StudentData
{
    /// "How sure are you?" after a final-check answer, before its feedback, when study.json has "askConfidence": true
    /// (Docs/Research_Data_Parameters.md). A module asks on its own answer buttons: the first three show Labels, the
    /// rest hide; the pick goes to logger.Confidence(questionId, Level(option)), then the buttons get their answers
    /// back and the feedback follows. A quiz that shows its questions together asks for each one after Submit.
    public static class ConfidenceAsk
    {
        public const string Prompt = "How sure are you?";
        public static readonly string[] Labels = { "I guessed", "Not sure", "I'm sure" };

        /// Asked only for a recorded student (logger not null) in a study that wants it. Read once per quiz.
        public static bool Enabled(object logger) => logger != null && StudentDataStore.Available && StudentDataStore.Study().askConfidence;

        /// Answer button 0, 1 or 2 is confidence 1 (guessed), 2 or 3 (sure); any other button is not an answer (-1).
        public static int Level(int option) => option >= 0 && option < Labels.Length ? option + 1 : -1;

        /// The prompt for question n of total (1-based) when the questions are asked about together after Submit.
        public static string PromptFor(int n, int total) => total > 1 ? $"Question {n}: how sure are you?" : Prompt;
    }
}
