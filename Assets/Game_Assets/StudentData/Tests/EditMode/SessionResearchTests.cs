using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace TeachingAndLearning.StudentData.Tests
{
    /// The research fields of a session log: per-question timing, the study context and the plan's provenance.
    public sealed class SessionResearchTests
    {
        string savedRoot, temp;

        [SetUp]
        public void SetUp()
        {
            savedRoot = StudentDataStore.Root;
            temp = Path.Combine(Path.GetTempPath(), "tl_research_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            StudentDataStore.Root = temp;
        }

        [TearDown]
        public void TearDown()
        {
            StudentDataStore.Root = savedRoot;
            try { Directory.Delete(temp, true); } catch (IOException) { }
        }

        static (List<float> seconds, List<int> changes, List<int> confidence) Fill(QuizItemTracker t, params string[] ids)
        {
            var s = new List<float>(); var c = new List<int>(); var k = new List<int>();
            foreach (var id in ids) t.Fill(id, s, c, k);
            return (s, c, k);
        }

        [Test]
        public void OneQuestionAtATime()
        {
            var t = new QuizItemTracker();
            t.Shown("q1", 10f);
            t.Picked("q1", 2, 14f);
            t.Shown("q2", 16f);
            t.Picked("q2", 0, 19f);
            t.Picked("q2", 1, 25f);
            t.Confidence("q2", 5);
            t.Hide(26f);
            var (s, c, k) = Fill(t, "q1", "q2", "q3");
            Assert.AreEqual(new List<float> { 4f, 9f, -1f }, s);
            Assert.AreEqual(new List<int> { 0, 1, -1 }, c);
            Assert.AreEqual(new List<int> { -1, 3, -1 }, k);
        }

        [Test]
        public void PanelOfQuestionsAndComingBack()
        {
            var t = new QuizItemTracker();
            t.ShownTogether(new[] { "a", "b" }, 0f);
            t.Picked("a", 1, 5f);
            t.Hide(8f);                  // left to look at something else
            t.Shown("b", 20f);           // came back to b alone: its time on screen keeps adding up
            t.Picked("b", 2, 23f);
            var (s, c, _) = Fill(t, "a", "b");
            Assert.AreEqual(new List<float> { 5f, 11f }, s);
            Assert.AreEqual(new List<int> { 0, 0 }, c);
            t.Clear();
            Assert.AreEqual(new List<float> { -1f }, Fill(t, "a").seconds);
        }

        [Test]
        public void ContextTakesStudyConditionAndPlanProvenance()
        {
            File.WriteAllText(Path.Combine(temp, "study.json"), "{\"studyId\":\"pilot\",\"site\":\"school-a\",\"facilitator\":\"f1\",\"condition\":\"control\"}");
            var plan = new PlanHeader { module = "speed", planId = "s01-p2", studentId = "s01", source = "llm", agentModel = "gpt-x", agentVersion = "1.1.0" };
            StudentDataStore.WriteAtomic(StudentDataStore.PlanPath("s01", "speed"), JsonUtility.ToJson(plan));

            var c = SessionResearch.NewContext(new RosterEntry { id = "s01" }, "speed", "s01-p2");
            Assert.AreEqual("pilot", c.studyId);
            Assert.AreEqual("control", c.condition);
            Assert.AreEqual("llm", c.planSource);
            Assert.AreEqual("gpt-x", c.planAgentModel);
            Assert.AreEqual(Application.version, c.appVersion);

            var own = SessionResearch.NewContext(new RosterEntry { id = "s01", condition = "adaptive" }, "speed", "s01-default");
            Assert.AreEqual("adaptive", own.condition);
            Assert.AreEqual("", own.planSource);   // another plan than the one on disk
        }

        // Written by the agent (Agent/tests/test_research.py test_plan_fingerprint_matches_the_game).
        const string AgentPlan = "{\n  \"schema\": 1,\n  \"module\": \"speed\",\n  \"planId\": \"s01-p2\",\n  \"studentId\": \"s01\",\n" +
            "  \"createdUtc\": \"\",\n  \"startLevel\": 0,\n  \"questionIds\": [],\n  \"rationale\": \"\",\n" +
            "  \"teacherNote\": \"Asha – très bien\",\n  \"source\": \"llm\",\n  \"agentModel\": \"gpt-x\",\n" +
            "  \"agentVersion\": \"\",\n  \"teacherEdited\": false,\n  \"agentHash\": \"bce1264a1c6b50a6\",\n  \"levels\": []\n}";

        [Test]
        public void PlanEditedMatchesTheAgent()
        {
            Assert.IsFalse(StudentDataStore.PlanTextEdited(AgentPlan));
            Assert.IsFalse(StudentDataStore.PlanTextEdited(AgentPlan.Replace("\n", "\r\n    ")));
            Assert.IsTrue(StudentDataStore.PlanTextEdited(AgentPlan.Replace("\"startLevel\": 0", "\"startLevel\": 1")));
            Assert.IsFalse(StudentDataStore.PlanTextEdited("{\"planId\": \"x\"}"));

            StudentDataStore.WriteAtomic(StudentDataStore.PlanPath("s01", "speed"), AgentPlan.Replace("gpt-x", "gpt-y"));
            Assert.IsTrue(SessionResearch.NewContext(new RosterEntry { id = "s01" }, "speed", "s01-p2").planTeacherEdited);
        }

        [Test]
        public void LoggerWritesResearchFields()
        {
            var log = ModuleSessionLogger.Begin("speed", new RosterEntry { id = "s01", condition = "adaptive" });
            log.LevelStarted();
            log.HintShown(true, "tip");
            log.HintShown(false);        // only the first hint of a level counts
            log.Attempt(0, "v1", false, "too_fast", true);
            log.QuestionShown("w1");
            log.AnswerPicked("w1", 2);
            log.Quiz(new[] { "w1", "w2" }, new[] { "speed", "speed" }, null, new[] { 2, -1 }, new[] { 2, 0 }, "final");
            log.End(SessionStatus.Ended);

            var saved = StudentDataStore.ReadJson<ModuleSessionLog>(StudentDataStore.SessionPath("s01", "speed", log.Log.sessionId));
            Assert.AreEqual(2, saved.schema);
            Assert.AreEqual("adaptive", saved.context.condition);
            Assert.AreEqual(1, saved.events.Count);
            Assert.AreEqual("hint", saved.events[0].type);
            Assert.IsTrue(saved.attempts[0].hintRequested);
            Assert.GreaterOrEqual(saved.attempts[0].hintAtSeconds, 0f);
            Assert.AreEqual(2, saved.quizzes[0].itemSeconds.Count);
            Assert.GreaterOrEqual(saved.quizzes[0].itemSeconds[0], 0f);
            Assert.AreEqual(-1f, saved.quizzes[0].itemSeconds[1]);
            Assert.AreEqual(new List<int> { 0, -1 }, saved.quizzes[0].answerChanges);
        }
    }
}
