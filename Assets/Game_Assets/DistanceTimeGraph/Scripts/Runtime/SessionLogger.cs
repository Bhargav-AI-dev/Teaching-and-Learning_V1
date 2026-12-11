using System;
using System.Collections.Generic;
using DistanceTimeGraph.Logic;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace DistanceTimeGraph
{
    /// Records one student's session for the personalisation agent: every run (course, rules, graph, result, why it
    /// failed, how long and how much the graph was edited) and every final check. The file is rewritten after each
    /// event; status is in_progress while playing, ended after TOPIC COMPLETE, incomplete if the game closes first.
    /// A guest (no student) is never recorded. The build, device, study condition, interruptions and comfort are
    /// recorded on their own (SessionResearch), as in every module.
    public class SessionLogger
    {
        readonly SessionLog log;
        readonly float startedAt;
        readonly SessionResearch research;
        readonly QuizItemTracker quizItems = new QuizItemTracker();
        float editFrom;
        float hintAt = -1;
        bool hintRequested;
        int edits, replays, pauses;

        public bool Open => log.status == "in_progress";

        public SessionLogger(RosterEntry student, SessionPlan plan, int startLevel)
        {
            var now = DateTime.UtcNow;
            log = new SessionLog
            {
                sessionId = now.ToString("yyyyMMdd'T'HHmmss'Z'"),
                studentId = student.id,
                studentName = string.IsNullOrEmpty(student.name) ? student.id : student.name,
                planId = plan != null ? plan.planId : $"{student.id}-default",
                startedUtc = Iso(now),
                startLevel = startLevel,
            };
            log.context = SessionResearch.NewContext(student, null, log.planId);
            startedAt = Time.realtimeSinceStartup;
            editFrom = startedAt;
            research = new SessionResearch(log.context, log.comfort, log.events, startedAt, () => { if (Open) Save(); });
            Save();
            Dtg.Log($"session {log.sessionId} started for {log.studentId} (plan {log.planId})");
        }

        // ---- counters for the next run ----
        public void CourseLoaded() { editFrom = Time.realtimeSinceStartup; edits = 0; replays = 0; hintAt = -1; hintRequested = false; }
        public void Edited() => edits++;
        public void Replayed() => replays++;
        public void Paused() => pauses++;

        /// The course's hint appeared (requested: the student asked for it). Only the first time per course counts.
        public void HintShown(bool requested = false, string detail = "")
        {
            if (!Open || hintAt >= 0) return;
            hintAt = Round(Time.realtimeSinceStartup - startedAt);
            hintRequested = requested;
            research.Add("hint", detail);
        }

        // ---- per-question timing for the next final check ----
        public void QuestionShown(string questionId) => quizItems.Shown(questionId, Time.realtimeSinceStartup);
        public void QuestionsShown(IEnumerable<string> questionIds) => quizItems.ShownTogether(questionIds, Time.realtimeSinceStartup);
        public void QuestionHidden() => quizItems.Hide(Time.realtimeSinceStartup);
        public void AnswerPicked(string questionId, int option) => quizItems.Picked(questionId, option, Time.realtimeSinceStartup);
        public void Confidence(string questionId, int level) => quizItems.Confidence(questionId, level);

        public void Attempt(int level, VariantSpec course, RunRules rules, IList<GraphPoint> points, RunProfile profile, bool hintShown)
        {
            if (!Open) return;
            float now = Time.realtimeSinceStartup;
            log.attempts.Add(new AttemptLog
            {
                level = level,
                variantId = course.id,
                course = course.Clone(),
                rules = rules != null ? rules.Clone() : new RunRules(),
                points = new List<GraphPoint>(points),
                success = profile.success,
                reason = profile.success ? "" : profile.reason,
                headline = profile.headline ?? "",
                detail = profile.detail ?? "",
                atSeconds = Round(now - startedAt),
                editSeconds = Round(now - editFrom),
                edits = edits,
                replays = replays,
                pauses = pauses,
                hintShown = hintShown,
                hintAtSeconds = hintAt,
                hintRequested = hintRequested,
            });
            // The next run's edit time starts when the student is back on the graph.
            editFrom = now; edits = 0; pauses = 0;
            Save();
        }

        public void Quiz(IList<AssessmentQuestion> questions, IList<int> answers, IList<int> missedLevels)
        {
            if (!Open) return;
            var q = new QuizLog { route = Assessment.RouteName(missedLevels), atSeconds = Round(Time.realtimeSinceStartup - startedAt) };
            quizItems.Hide(Time.realtimeSinceStartup);
            for (int i = 0; i < questions.Count; i++)
            {
                q.questionIds.Add(questions[i].id);
                q.concepts.Add(questions[i].concept);
                q.prompts.Add(questions[i].prompt);
                int a = i < answers.Count ? answers[i] : -1;
                q.answers.Add(a);
                q.correct.Add(a == questions[i].correct);
                quizItems.Fill(questions[i].id, q.itemSeconds, q.answerChanges, q.confidence);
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
            log.status = status;
            log.endedUtc = Iso(DateTime.UtcNow);
            research.Stop();
            Save();
            Dtg.Log($"session {log.sessionId} {status}");
        }

        void Save()
        {
            log.seconds = Round(Time.realtimeSinceStartup - startedAt);
            StudentStore.WriteSession(log);
        }

        static float Round(float s) => Mathf.Round(s * 10f) / 10f;
        static string Iso(DateTime t) => t.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'");
    }
}
