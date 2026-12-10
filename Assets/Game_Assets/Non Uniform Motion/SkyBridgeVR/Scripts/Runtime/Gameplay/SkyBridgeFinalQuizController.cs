using System;
using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Exactly three final concept questions, options shuffled per attempt, no correctness shown before submission.
    /// Submit is accepted once, and only when all three are answered. Recovery answers never enter this score.
    /// </summary>
    public sealed class SkyBridgeFinalQuizController
    {
        public const int QuestionCount = 3;

        readonly SkyBridgeQuestionDefinition[] questions;
        readonly Random random;
        readonly SkyBridgeShuffledQuestion[] shown = new SkyBridgeShuffledQuestion[QuestionCount];
        readonly int[] answers = new int[QuestionCount];

        public bool Submitted { get; private set; }
        public int Score { get; private set; } = -1;

        public SkyBridgeFinalQuizController(IList<SkyBridgeQuestionDefinition> finalQuestions, int seed)
        {
            if (finalQuestions == null || finalQuestions.Count != QuestionCount) throw new ArgumentException("The final check needs exactly three questions.");
            questions = new SkyBridgeQuestionDefinition[QuestionCount];
            for (int i = 0; i < QuestionCount; i++)
                questions[i] = finalQuestions[i] ?? throw new ArgumentException("Final question " + (i + 1) + " missing.");
            random = new Random(seed);
            Begin();
        }

        public SkyBridgeShuffledQuestion this[int i] => shown[i];

        /// <summary>A fresh attempt: answers cleared, option order reshuffled.</summary>
        public void Begin()
        {
            for (int i = 0; i < QuestionCount; i++) { shown[i] = new SkyBridgeShuffledQuestion(questions[i], random); answers[i] = -1; }
            Submitted = false;
            Score = -1;
        }

        public int Answer(int question) => answers[question];

        public void Select(int question, int option)
        {
            if (Submitted || question < 0 || question >= QuestionCount) return;
            if (option < 0 || option >= shown[question].options.Length) return;
            answers[question] = option;
        }

        public bool AllAnswered
        {
            get { foreach (var a in answers) if (a < 0) return false; return true; }
        }

        public bool IsCorrect(int question) => answers[question] >= 0 && shown[question].IsCorrect(answers[question]);

        /// <summary>The chosen option in authoring order (0 = correct), -1 when unanswered: for the session log.</summary>
        public int OriginalAnswer(int question) => answers[question] < 0 ? -1 : shown[question].originalIndex[answers[question]];

        /// <summary>Scores once; -1 if not all answered or already submitted.</summary>
        public int Submit()
        {
            if (Submitted || !AllAnswered) return -1;
            int s = 0;
            for (int i = 0; i < QuestionCount; i++) if (IsCorrect(i)) s++;
            Submitted = true;
            Score = s;
            return s;
        }
    }
}
