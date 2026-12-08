using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Seen variants and the most recent variant for one level.</summary>
    [Serializable]
    public sealed class VelocityLevelHistory
    {
        public List<int> seenVariants = new List<int>();
        public int recentVariant = -1;
        public int attempts;
        public int successes;          // successful runs since the level was (re)opened
        public bool completed;

        public void Clear() { seenVariants.Clear(); recentVariant = -1; attempts = 0; successes = 0; completed = false; }
    }

    /// <summary>
    /// Session state: active level, completed levels, seen/recent variants, quiz answers and preferences.
    /// Pure data so the routing and variant rules can be tested without a scene.
    /// </summary>
    [Serializable]
    public sealed class VelocitySessionProgress
    {
        public const int LevelCount = 3;
        public const int QuestionCount = 3;

        [SerializeField] int activeLevel;
        [SerializeField] VelocityLevelHistory[] levels = { new VelocityLevelHistory(), new VelocityLevelHistory(), new VelocityLevelHistory() };
        [SerializeField] int[] quizAnswers = { -1, -1, -1 };
        [SerializeField] List<string> askedQuestions = new List<string>();   // every final-check question asked this session
        [SerializeField] List<string> lastQuestions = new List<string>();    // the ones on the latest check
        [SerializeField] bool hapticsEnabled = true;
        [SerializeField, Range(0f, 1f)] float audioVolume = 0.8f;

        public int ActiveLevel => activeLevel;
        public bool HapticsEnabled { get => hapticsEnabled; set => hapticsEnabled = value; }
        public float AudioVolume { get => audioVolume; set => audioVolume = Mathf.Clamp01(value); }

        public VelocityLevelHistory History(int level) { return levels[Mathf.Clamp(level, 0, LevelCount - 1)]; }

        public void SetActiveLevel(int level) { activeLevel = Mathf.Clamp(level, 0, LevelCount - 1); }

        public bool IsComplete(int level) { return History(level).completed; }
        public void MarkComplete(int level) { History(level).completed = true; }

        /// <summary>Counts one successful run; the level is complete once <paramref name="required"/> runs succeeded.</summary>
        public bool CountSuccess(int level, int required)
        {
            var h = History(level);
            h.successes++;
            if (h.successes >= Mathf.Max(1, required)) h.completed = true;
            return h.completed;
        }
        public bool AllLevelsComplete() { for (int i = 0; i < LevelCount; i++) if (!levels[i].completed) return false; return true; }

        public void MarkVariantUsed(int level, int variantIndex)
        {
            var h = History(level);
            if (!h.seenVariants.Contains(variantIndex)) h.seenVariants.Add(variantIndex);
            h.recentVariant = variantIndex;
            h.attempts++;
        }

        /// <summary>Clears completion for levels from <paramref name="fromLevel"/> upward. Seen/recent variants are kept so a
        /// review never repeats the most recent setup.</summary>
        public void ResetCompletionFrom(int fromLevel)
        {
            for (int i = Mathf.Max(0, fromLevel); i < LevelCount; i++) { levels[i].completed = false; levels[i].successes = 0; }
        }

        public int GetAnswer(int question) { return quizAnswers[question]; }
        public void SetAnswer(int question, int choice) { quizAnswers[question] = choice; }
        public bool AllAnswered() { for (int i = 0; i < QuestionCount; i++) if (quizAnswers[i] < 0) return false; return true; }
        public void ClearQuizAnswers() { for (int i = 0; i < QuestionCount; i++) quizAnswers[i] = -1; }

        public List<string> AskedQuestions => askedQuestions;
        public List<string> LastQuestions => lastQuestions;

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

        /// <summary>LOCKED / CURRENT / COMPLETE for the right-hand level board.</summary>
        public VelocityLevelBoardState BoardState(int level, bool inAssessment)
        {
            if (History(level).completed) return VelocityLevelBoardState.Complete;
            if (!inAssessment && level == activeLevel) return VelocityLevelBoardState.Current;
            return VelocityLevelBoardState.Locked;
        }

        /// <summary>Starts a clean session but keeps accessibility/audio preferences.</summary>
        public void ResetSession()
        {
            activeLevel = 0;
            for (int i = 0; i < LevelCount; i++) levels[i].Clear();
            ClearQuizAnswers();
            askedQuestions.Clear();
            lastQuestions.Clear();
        }
    }

    public enum VelocityLevelBoardState { Locked, Current, Complete }
}