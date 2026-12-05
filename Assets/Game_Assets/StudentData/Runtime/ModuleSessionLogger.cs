using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.StudentData
{
    /// Records one student's session in a module for the personalisation agent, in the shared format. The file is
    /// rewritten after each run and final check. Call End(Ended) when the topic is complete; if the game closes first,
    /// call End(Incomplete) from OnApplicationQuit / OnDestroy. A guest is never recorded: Begin returns null.
    /// The build, device, study condition, interruptions and comfort are recorded on their own (SessionResearch).
    ///
    ///     logger = ModuleSessionLogger.Begin("uniform_motion", CurrentStudent.Student, plan?.planId, startLevel);
    ///     logger?.LevelStarted();
    ///     logger?.HintShown();                                  when the level's hint appears
    ///     logger?.Attempt(level, variantId, success, reason, hintShown, new NamedValue("speed", 4));
    ///     logger?.QuestionShown("q3"); logger?.AnswerPicked("q3", 1);   for each final-check question
    ///     logger?.Quiz(ids, concepts, prompts, answers, correctAnswers, route);
    ///     logger?.End(SessionStatus.Ended);
    public class ModuleSessionLogger
    {
        readonly ModuleSessionLog log;
        readonly float startedAt;
        readonly SessionResearch research;
        readonly QuizItemTracker quizItems = new QuizItemTracker();
        float editFrom;
        float hintAt = -1;
        bool hintRequested;
        int edits, replays, pauses;

        public bool Open => log.status == SessionStatus.InProgress;
        public ModuleSessionLog Log => log;

        ModuleSessionLogger(string module, RosterEntry student, string planId, int startLevel)
        {
            var now = DateTime.UtcNow;
            log = new ModuleSessionLog
            {
                module = module,
                sessionId = now.ToString("yyyyMMdd'T'HHmmss'Z'"),
                studentId = student.id,
                studentName = student.DisplayName,
                planId = string.IsNullOrEmpty(planId) ? $"{student.id}-default" : planId,
                startedUtc = Iso(now),
                startLevel = startLevel,
            };
            log.context = SessionResearch.NewContext(student, module, log.planId);
            startedAt = Time.realtimeSinceStartup;
            editFrom = startedAt;
            research = new SessionResearch(log.context, log.comfort, log.events, startedAt, () => { if (Open) Save(); });
            Save();
        }

        /// A logger for the student, or null for a guest or when there is no StudentData folder.
        public static ModuleSessionLogger Begin(string module, RosterEntry student, string planId = null, int startLevel = 0)
        {
            if (student == null || !StudentDataStore.IsSafeId(student.id) || !StudentDataStore.IsSafeId(module)) return null;
            if (!StudentDataStore.Available) return null;
            return new ModuleSessionLogger(module, student, planId, startLevel);
        }

        // ---- counters for the next run
        public void LevelStarted()
        {
            editFrom = Time.realtimeSinceStartup; edits = 0; replays = 0; pauses = 0;
            hintAt = -1; hintRequested = false;
        }
        public void Edited() => edits++;
        public void Replayed() => replays++;
        public void Paused() => pauses++;

        /// The level's hint appeared (requested: the student asked for it). Only the first time per level counts.
        public void HintShown(bool requested = false, string detail = "")
        {
            if (!Open || hintAt >= 0) return;
            hintAt = SessionResearch.Round(Time.realtimeSinceStartup - startedAt);
            hintRequested = requested;
            research.Add("hint", detail);
        }

        public void Attempt(int level, string variantId, bool success, string reason, bool hintShown = false, params NamedValue[] values)
        {
            if (!Open) return;
            float now = Time.realtimeSinceStartup;
            log.attempts.Add(new ModuleAttempt
            {
                level = level,
                variantId = variantId ?? "",
                success = success,
                reason = success ? "" : reason ?? "",
                atSeconds = Round(now - startedAt),
                editSeconds = Round(now - editFrom),
                edits = edits,
                replays = replays,
                pauses = pauses,
                hintShown = hintShown,
                hintAtSeconds = hintAt,
                hintRequested = hintRequested,
                values = values != null ? new List<NamedValue>(values) : new List<NamedValue>(),
            });
            editFrom = now; edits = 0; pauses = 0;
            Save();
        }

        // ---- per-question timing for the next final check
        public void QuestionShown(string questionId) => quizItems.Shown(questionId, Time.realtimeSinceStartup);
        public void QuestionsShown(IEnumerable<string> questionIds) => quizItems.ShownTogether(questionIds, Time.realtimeSinceStartup);
        public void QuestionHidden() => quizItems.Hide(Time.realtimeSinceStartup);
        public void AnswerPicked(string questionId, int option) => quizItems.Picked(questionId, option, Time.realtimeSinceStartup);
        /// 1 guessing .. 3 sure.
        public void Confidence(string questionId, int level) => quizItems.Confidence(questionId, level);

        /// One final check. correctAnswers[i] is the right option of question i; answers[i] is -1 when unanswered.
        public void Quiz(IList<string> questionIds, IList<string> concepts, IList<string> prompts, IList<int> answers,
                         IList<int> correctAnswers, string route = "")
        {
            if (!Open) return;
            var q = new ModuleQuiz { route = route ?? "", atSeconds = Round(Time.realtimeSinceStartup - startedAt) };
            quizItems.Hide(Time.realtimeSinceStartup);
            for (int i = 0; i < questionIds.Count; i++)
            {
                q.questionIds.Add(questionIds[i]);
                q.concepts.Add(i < concepts.Count ? concepts[i] : "");
                q.prompts.Add(prompts != null && i < prompts.Count ? prompts[i] : "");
                int a = i < answers.Count ? answers[i] : -1;
                q.answers.Add(a);
                q.correct.Add(i < correctAnswers.Count && a >= 0 && a == correctAnswers[i]);
                quizItems.Fill(questionIds[i], q.itemSeconds, q.answerChanges, q.confidence);
            }
            quizItems.Clear();
            q.score = q.correct.FindAll(c => c).Count;
            log.quizzes.Add(q);
            Save();
        }

        /// ended (topic complete) or incomplete (the game closed or the student left). Only the first call counts.
        public void End(string status)
        {
            if (!Open) return;
            log.status = status == SessionStatus.Ended ? SessionStatus.Ended : SessionStatus.Incomplete;
            log.endedUtc = Iso(DateTime.UtcNow);
            research.Stop();
            Save();
        }

        void Save()
        {
            log.seconds = Round(Time.realtimeSinceStartup - startedAt);
            StudentDataStore.WriteSession(log);
        }

        static float Round(float s) => Mathf.Round(s * 10f) / 10f;
        static string Iso(DateTime t) => t.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'");
    }
}
