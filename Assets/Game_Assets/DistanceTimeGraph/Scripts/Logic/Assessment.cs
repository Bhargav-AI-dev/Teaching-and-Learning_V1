using System;
using System.Collections.Generic;
using System.Linq;

namespace DistanceTimeGraph.Logic
{
    /// A final-check question. The built-in three live in Assessment.Questions(); a class's own bank is
    /// StudentData/question_bank.json (same fields). `level` (1-3) is the level whose idea the question checks.
    [Serializable]
    public class AssessmentQuestion
    {
        public string id = "";
        public string concept = "";   // rising | flat | falling | speed | reading
        public int level = 1;
        public int difficulty = 1;    // 1 easy .. 3 hard
        public string prompt;
        public string[] options;
        public int correct;
        public string explanation = "";

        public AssessmentQuestion Clone()
        {
            var c = (AssessmentQuestion)MemberwiseClone();
            c.options = options == null ? null : (string[])options.Clone();
            return c;
        }
    }

    /// The final check: one question per level (1-3 questions on the panel), all answered before submitting. Levels
    /// with a failed run this session get a harder question. Every missed question sends only its own level back for
    /// practice, followed by new questions on those levels; all correct completes the topic.
    public static class Assessment
    {
        public const string Title = "FINAL CHECK · WHAT DID YOU DISCOVER?";
        public const int MaxQuestions = 3;

        public static AssessmentQuestion[] Questions() => new[]
        {
            new AssessmentQuestion
            {
                id = "rise-steeper", concept = "rising", level = 1, difficulty = 1,
                prompt = "What does a steeper upward graph segment make the car do?",
                options = new[] { "Move away from the start faster", "Remain at the same distance", "Move back toward the start" },
                correct = 0
            },
            new AssessmentQuestion
            {
                id = "flat-wait", concept = "flat", level = 2, difficulty = 1,
                prompt = "The graph remains at 40 m from 6 s to 9 s. What does the car do?",
                options = new[] { "Moves forward for three seconds", "Waits at 40 m for three seconds", "Returns to the start" },
                correct = 1
            },
            new AssessmentQuestion
            {
                id = "fall-return", concept = "falling", level = 3, difficulty = 1,
                prompt = "The graph falls from 60 m to 20 m as time increases. What does this mean?",
                options = new[] { "The car moves back toward the start", "The car remains at 60 m", "The car instantly resets" },
                correct = 0
            },
        };

        /// One question for each level in `levels` (0-based), in level order. A failed level gets the hardest unasked
        /// question; otherwise a preferred (planned) question first, then the easiest unasked one. Questions already
        /// asked this session are used again only when a level has nothing new.
        public static List<AssessmentQuestion> Pick(IList<AssessmentQuestion> bank, IList<string> preferred, IEnumerable<int> levels,
            ICollection<int> failedLevels, ICollection<string> asked)
        {
            var chosen = new List<AssessmentQuestion>();
            preferred = preferred ?? new List<string>();
            foreach (int level in levels.Distinct().OrderBy(l => l).Take(MaxQuestions))
            {
                var all = bank.Where(q => q.level == level + 1).ToList();
                var pool = all.Where(q => asked == null || !asked.Contains(q.id)).ToList();
                if (pool.Count == 0) pool = all;
                if (pool.Count == 0) continue;
                bool failed = failedLevels != null && failedLevels.Contains(level);
                var best = pool
                    .Select((q, i) => (q, i))
                    .OrderBy(x => failed ? -x.q.difficulty : 0)
                    .ThenBy(x => preferred.Contains(x.q.id) ? 0 : 1)
                    .ThenBy(x => x.q.difficulty)
                    .ThenBy(x => x.i)
                    .First().q;
                chosen.Add(best);
            }
            return chosen;
        }

        /// -1 means unanswered.
        public static bool AllAnswered(IList<int> answers, int count)
        {
            if (answers == null || answers.Count < count) return false;
            for (int i = 0; i < count; i++) if (answers[i] < 0) return false;
            return true;
        }

        public static int Score(IList<AssessmentQuestion> questions, IList<int> answers)
        {
            int n = 0;
            for (int i = 0; i < questions.Count && i < answers.Count; i++) if (answers[i] == questions[i].correct) n++;
            return n;
        }

        /// The levels (0-based, ascending) whose questions were missed: each goes back for practice. Empty = topic complete.
        public static List<int> MissedLevels(IList<AssessmentQuestion> questions, IList<int> answers)
        {
            var levels = new SortedSet<int>();
            for (int i = 0; i < questions.Count; i++)
                if (i >= answers.Count || answers[i] != questions[i].correct) levels.Add(Math.Max(0, questions[i].level - 1));
            return levels.ToList();
        }

        public static string RouteName(IList<int> missed) =>
            missed.Count == 0 ? "NextTopic" : "Practise:" + string.Join(",", missed.Select(l => l + 1));

        public static string ResultTitle(int score, int total) => score >= total ? "TOPIC COMPLETE" : $"{score} OF {total} CORRECT";

        public static string ResultMessage(IList<int> missed)
        {
            if (missed.Count == 0) return "You understand how graph shape controls straight-line motion.";
            string names = string.Join(" and ", missed.Select(l => $"Level {l + 1}"));
            return $"Practise {names} again with a new route, then answer new questions about {(missed.Count == 1 ? "it" : "them")}.";
        }

        public static string ResultButton(IList<int> missed) =>
            missed.Count == 0 ? "NEXT TOPIC" : $"PRACTISE LEVEL {missed[0] + 1}";
    }


    /// The 13 steps of the topic (plus the failure review inside a level).
    public enum GameState
    {
        Introduction,
        Level1Edit, Level1Run, Level1Complete,
        Level2Edit, Level2Run, Level2Complete,
        Level3Edit, Level3Run, Level3Complete,
        FinalAssessment, AssessmentResult, NextTopicOrReview,
        AttemptRecorded
    }

    public static class GameStates
    {
        public static GameState Edit(int level) => level == 0 ? GameState.Level1Edit : level == 1 ? GameState.Level2Edit : GameState.Level3Edit;
        public static GameState Run(int level) => level == 0 ? GameState.Level1Run : level == 1 ? GameState.Level2Run : GameState.Level3Run;
        public static GameState Complete(int level) => level == 0 ? GameState.Level1Complete : level == 1 ? GameState.Level2Complete : GameState.Level3Complete;

        /// The graph can only be edited in the three edit states: never during a run, a popup or the assessment.
        public static bool CanEdit(GameState s) => s == GameState.Level1Edit || s == GameState.Level2Edit || s == GameState.Level3Edit;
    }

    /// One recorded run: the graph, the car motion it produced and whether it met the goal.
    [Serializable]
    public class AttemptRecord
    {
        public string variantId;
        public int level;
        public GraphPoint[] points;
        public RunProfile profile;
        public bool success;
        public string summary;
    }

    /// Everything that is reset by the routing rules, and what is not (settings).
    [Serializable]
    public class ProgressData
    {
        public bool[] levelComplete = new bool[3];
        public string[] completedVariant = new string[3];
        public List<AttemptRecord> attempts = new List<AttemptRecord>();
        public int[] answers = { -1, -1, -1 };
        // Kept through every reset.
        public float audioVolume = 1f;
        public float textScale = 1f;

        public const int VisibleAttempts = 3;

        public void Record(AttemptRecord a) => attempts.Add(a);

        /// The last few attempts of a level, newest last.
        public List<AttemptRecord> Recent(int level)
        {
            var list = attempts.FindAll(a => a.level == level);
            if (list.Count > VisibleAttempts) list.RemoveRange(0, list.Count - VisibleAttempts);
            return list;
        }

        public void ClearAnswers() { for (int i = 0; i < answers.Length; i++) answers[i] = -1; }

        /// Missed final-check questions: only those levels, their attempts and the answers are cleared. Settings stay.
        public void ResetLevels(IEnumerable<int> levels)
        {
            foreach (int i in levels) { levelComplete[i] = false; attempts.RemoveAll(a => a.level == i); }
            ClearAnswers();
        }
    }
}
