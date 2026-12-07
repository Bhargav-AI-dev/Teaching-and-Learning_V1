using System.Collections.Generic;
using System.IO;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Connects the game to the shared StudentData folder and the tutor agent (Agent/tutor_agent/modules/distance_displacement).
    ///  - reads the question bank (distance_displacement/question_bank.json), falling back to the built-in defaults;
    ///  - reads the student's plan (students/&lt;id&gt;/distance_displacement/plan.json, NSPlanLoader): each level's tier, its
    ///    concept question and the start level. No plan, a guest or a bad plan: the default lesson (tiers 1/1/1);
    ///  - logs the session in the common format (sessions/&lt;time&gt;.json) with the plan's id: ONE attempt per level run
    ///    (variantId = the walks joined by '+', so the tier shows; mistakes and the tier as values) and one quiz per level
    ///    (route L1/L2/L3) with each question's FIRST answer.
    /// A guest (or no StudentData folder) plays the default lesson and nothing is written.
    /// </summary>
    public sealed class NSSessionRecorder
    {
        ModuleSessionLogger logger;

        public NSQuestionBank Bank { get; private set; }
        public NSActivePlan Plan { get; private set; }
        public RosterEntry Student { get; private set; }
        public bool Recording { get { return logger != null && logger.Open; } }

        /// <summary>Loads the bank and the plan and opens the session log for the student (null = guest).</summary>
        public void Begin(RosterEntry student)
        {
            Student = student;
            Bank = LoadBank();
            Plan = NSPlanLoader.Load(student, Bank);
            Debug.Log("[Number Smash] " + (student != null ? "student " + student.id : "guest") + ", question bank: " + Bank.Source +
                      ", plan: " + (Plan.IsDefault ? "none (default lesson)" : Plan.planId));
            logger = student != null ? ModuleSessionLogger.Begin(NSQuestionBank.ModuleKey, student, Plan.IsDefault ? null : Plan.planId, Plan.startLevel) : null;
        }

        static NSQuestionBank LoadBank()
        {
            try
            {
                if (StudentDataStore.Available)
                {
                    string path = StudentDataStore.BankPath(NSQuestionBank.ModuleKey);
                    if (File.Exists(path))
                    {
                        var file = StudentDataStore.ReadJson<NSBankFile>(path);
                        if (file != null && file.questions != null && file.questions.Count > 0) return NSQuestionBank.FromFile(file, path);
                    }
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[Number Smash] question bank not read: " + e.Message); }
            return NSQuestionBank.Defaults();
        }

        public void LevelStarted() { if (logger != null) logger.LevelStarted(); }

        /// <summary>Counters for one level run (NSGameManager fills them while the level is played).</summary>
        public sealed class LevelRun
        {
            public readonly List<string> Walks = new List<string>();
            public int Tier = 1;
            public int WrongPunches, SoftPunches, WrongWindows;
            public string FirstMistake = "";
            public void Mistake(string reason) { if (FirstMistake.Length == 0) FirstMistake = reason; }
        }

        public void LevelDone(int level, LevelRun run, NSAssessment questions)
        {
            if (logger == null || run == null || questions == null) return;
            int right = questions.FirstTryCount, count = questions.Count;
            bool success = run.WrongWindows == 0 && right == count;
            string reason = run.FirstMistake.Length > 0 ? run.FirstMistake : "wrong_answer";
            logger.Attempt(level, string.Join("+", run.Walks), success, reason, false,
                new NamedValue("wrongPunches", run.WrongPunches), new NamedValue("softPunches", run.SoftPunches),
                new NamedValue("wrongWindows", run.WrongWindows), new NamedValue("questions", count),
                new NamedValue("firstTryRight", right), new NamedValue("tier", run.Tier));
            Quiz(questions, "L" + (level + 1));
        }

        public void QuestionShown(string id) { if (logger != null) logger.QuestionShown(id); }

        public void AnswerPicked(string id, int option) { if (logger != null) logger.AnswerPicked(id, option); }

        /// <summary>One level's questions: the first answer to each and the right option.</summary>
        void Quiz(NSAssessment run, string route)
        {
            if (run.FirstAnswers.Count == 0) return;
            var ids = new List<string>(); var concepts = new List<string>(); var prompts = new List<string>();
            var answers = new List<int>(); var correct = new List<int>();
            for (int i = 0; i < run.FirstAnswers.Count && i < run.Items.Count; i++)
            {
                var q = run.Items[i];
                ids.Add(q.id); concepts.Add(q.concept); prompts.Add(q.prompt.Replace("\n", " "));
                answers.Add(run.FirstAnswers[i]);
                correct.Add(q.correct);
            }
            logger.Quiz(ids, concepts, prompts, answers, correct, route);
        }

        public void End(bool completed)
        {
            if (logger == null) return;
            logger.End(completed ? SessionStatus.Ended : SessionStatus.Incomplete);
        }
    }
}
