using System;
using System.Collections.Generic;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Level completion, attempts, hints, variant history, quiz answers and learner preferences.</summary>
    [Serializable]
    public sealed class UniformMotionSessionProgress
    {
        public const int LevelCount = 3;

        public bool[] levelComplete = new bool[LevelCount];
        public int[] successes = new int[LevelCount];
        public int[] attempts = new int[LevelCount];
        public int[] failures = new int[LevelCount];
        public int[] hintsUsed = new int[LevelCount];
        public string[] lastVariant = { "", "", "" };
        public List<string>[] seenVariants = { new List<string>(), new List<string>(), new List<string>() };
        public int[] quizAnswers = { -1, -1, -1 };
        public int quizRounds;
        public List<string> askedQuestions = new List<string>();   // every final-check question asked this session
        public List<string> lastQuestions = new List<string>();    // the ones on the latest check
        public bool seated;
        public bool generousTolerance;
        public bool hapticsEnabled = true;
        public bool smoothTurn;

        public void ApplyDefaults(UniformMotionGameSettings settings)
        {
            if (settings == null) return;
            seated = settings.seatedDefault;
            generousTolerance = settings.generousDefault;
            hapticsEnabled = settings.hapticsDefault;
        }

        public void RecordVariant(UniformMotionLevelId level, string id)
        {
            int i = (int)level;
            lastVariant[i] = id;
            if (!seenVariants[i].Contains(id)) seenVariants[i].Add(id);
        }

        /// <summary>Clears completion and trial progress of one level (variant history is kept).</summary>
        public void ResetLevel(UniformMotionLevelId level)
        {
            int i = (int)level;
            levelComplete[i] = false;
            successes[i] = 0;
        }

        public void ClearQuiz() { for (int i = 0; i < quizAnswers.Length; i++) quizAnswers[i] = -1; }

        /// <summary>Remembers the questions of a final check, so a retake asks different ones.</summary>
        public void RecordQuestions(IEnumerable<string> ids)
        {
            lastQuestions.Clear();
            foreach (var id in ids)
            {
                lastQuestions.Add(id);
                if (!askedQuestions.Contains(id)) askedQuestions.Add(id);
            }
        }

        public int TotalAttempts { get { int n = 0; for (int i = 0; i < LevelCount; i++) n += attempts[i]; return n; } }
    }
}