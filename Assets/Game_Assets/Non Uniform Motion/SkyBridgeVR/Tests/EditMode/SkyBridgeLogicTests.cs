using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.Tests
{
    /// <summary>Pure logic: entry parsing, motion model and clock, repair one-shot, interval recording, variant deck,
    /// life slots, recovery questions, final quiz, routing and state transitions.</summary>
    public sealed class SkyBridgeLogicTests
    {
        static SkyBridgeVariantDefinition Variant(float dt, float[] d, int[] existing, string id = "T")
        {
            var v = ScriptableObject.CreateInstance<SkyBridgeVariantDefinition>();
            v.variantId = id; v.spanDuration = dt; v.distances = d; v.existingSpans = existing;
            return v;
        }

        // ------------------------------------------------------------------ numeric entry

        [TestCase("", false)] [TestCase("   ", false)] [TestCase(".", false)] [TestCase("1..2", false)] [TestCase("1.2.3", false)]
        [TestCase("-3", false)] [TestCase("abc", false)] [TestCase("0", false)] [TestCase("NaN", false)] [TestCase("1e5", false)]
        [TestCase("1234567", false)] [TestCase("3", true)] [TestCase("2.5", true)] [TestCase("2,5", true)] [TestCase(".5", true)] [TestCase("7.", true)]
        public void ParsesOnlyPositiveDecimals(string text, bool ok)
        {
            Assert.AreEqual(ok, SkyBridgeMath.TryParseDistance(text, out double v));
            if (ok) Assert.Greater(v, 0);
        }

        [Test]
        public void ComparesWithinTolerance()
        {
            Assert.IsTrue(SkyBridgeMath.Matches(3.0, 3.0));
            Assert.IsTrue(SkyBridgeMath.Matches(3.01, 3.0));
            Assert.IsTrue(SkyBridgeMath.Matches(2.99, 3.0));
            Assert.IsFalse(SkyBridgeMath.Matches(3.02, 3.0));
            Assert.IsFalse(SkyBridgeMath.Matches(2.0, 3.0));
            SkyBridgeMath.TryParseDistance("2,5", out double comma);
            Assert.IsTrue(SkyBridgeMath.Matches(comma, 2.5));
        }

        // ------------------------------------------------------------------ motion

        [Test]
        public void MotionModelEndpointsAndSamplesAreExact()
        {
            var v = Variant(5f, new[] { 2f, 3f, 5f }, new[] { 1 });
            var m = new SkyBridgeMotionModel(v.BuildSegments());
            Assert.AreEqual(0, m.PositionAt(0));
            Assert.AreEqual(2, m.PositionAt(5), 1e-12);
            Assert.AreEqual(5, m.PositionAt(10), 1e-12);
            Assert.AreEqual(10, m.PositionAt(15), 1e-12);
            Assert.AreEqual(1.0, m.PositionAt(2.5), 1e-12);
            Assert.AreEqual(3.5, m.PositionAt(7.5), 1e-12);
            Assert.AreEqual(10, m.PositionAt(99), 1e-12);
            CollectionAssert.AreEqual(new double[] { 0, 2, 5, 10 }, m.BoundaryPositions());
            for (double t = 0.05; t < 15; t += 0.37) Assert.GreaterOrEqual(m.PositionAt(t), m.PositionAt(t - 0.05), "forward only");
            Object.DestroyImmediate(v);
        }

        [TestCase(0.011f)] [TestCase(0.0166f)] [TestCase(0.1f)] [TestCase(0.7f)] [TestCase(3f)]
        public void ClockStopsExactlyOnTheBoundaryForAnyStep(float step)
        {
            var v = Variant(2.5f, new[] { 2.5f, 5f, 7.5f, 5f, 2.5f, 7.5f }, new int[0]);
            var m = new SkyBridgeMotionModel(v.BuildSegments());
            var clock = new SkyBridgeSimulationClock();
            var rec = new SkyBridgeIntervalRecorder();
            for (int i = 0; i < m.Count; i++)
            {
                clock.RunUntil(m[i].tEnd);
                int guard = 0;
                while (!clock.Tick(step)) { if (++guard == 7) { clock.Pause(); Assert.IsFalse(clock.Tick(step)); clock.Resume(); } Assert.Less(guard, 100000); }
                Assert.AreEqual(m[i].tEnd, clock.Time, 0, "exact end");
                Assert.IsTrue(rec.Record(m, i, clock));
            }
            Assert.AreEqual(30, rec.TotalDistance, 1e-9);
            Assert.AreEqual(15, rec.TotalTime, 1e-9);
            CollectionAssert.AreEqual(new[] { 2.5, 5, 7.5, 5, 2.5, 7.5 }, rec.Samples.Select(s => System.Math.Round(s.Distance, 9)).ToArray());
            Object.DestroyImmediate(v);
        }

        [Test]
        public void RecorderRefusesOutOfOrderOrEarlySamples()
        {
            var v = Variant(5f, new[] { 2f, 3f, 5f }, new[] { 1 });
            var m = new SkyBridgeMotionModel(v.BuildSegments());
            var clock = new SkyBridgeManualClock { Time = 4.9 };
            var rec = new SkyBridgeIntervalRecorder();
            Assert.IsFalse(rec.Record(m, 0, clock), "before the boundary");
            clock.Time = 5;
            Assert.IsFalse(rec.Record(m, 1, clock), "out of order");
            Assert.IsTrue(rec.Record(m, 0, clock));
            Assert.AreEqual("5 s • 2 m", rec.Samples[0].Strip);
            Object.DestroyImmediate(v);
        }

        // ------------------------------------------------------------------ repair

        [Test]
        public void RepairIsJudgedOnceAndIgnoresMalformedAndStaleEntries()
        {
            var v = Variant(5f, new[] { 2f, 3f, 5f }, new[] { 1 });
            var seg = v.BuildSegments()[1];
            var r = new SkyBridgeRepairController();
            r.Begin(seg, "L1-A", 7);
            Assert.IsNull(r.Submit("", 7));
            Assert.IsNull(r.Submit("3..", 7));
            Assert.IsNull(r.Submit("3", 6), "stale attempt id");
            var res = r.Submit("2", 7);
            Assert.NotNull(res);
            Assert.IsFalse(res.correct);
            Assert.AreEqual(3, res.required, 1e-12);
            Assert.AreEqual("d = 0.6 × 5 = 3 m", res.Substitution);
            Assert.IsNull(r.Submit("3", 7), "second submission ignored");
            r.Begin(seg, "L1-A", 8);
            var ok = r.Submit("3.004", 8);
            Assert.IsTrue(ok.correct);
            Assert.AreEqual(3, ok.required, 0, "geometry uses the authoritative length, not the typed one");
            Object.DestroyImmediate(v);
        }

        [Test]
        public void ChoicesHoldTheAnswerOnceWithTwoDistinctDistractors()
        {
            var v = Variant(5f, new[] { 4f, 6f, 10f, 5f, 15f, 2.5f }, new int[0]);
            var segs = v.BuildSegments();
            for (int seed = 1; seed < 60; seed++)
                foreach (var s in segs)
                {
                    var options = SkyBridgeChoiceGenerator.Make(s, new System.Random(seed), out int correct);
                    Assert.AreEqual(3, options.Length);
                    Assert.AreEqual(s.length, options[correct], 1e-9, "the correct length is offered");
                    Assert.AreEqual(1, options.Count(o => System.Math.Abs(o - s.length) < 0.01), "exactly once");
                    Assert.IsTrue(options.All(o => o > 0 && !double.IsInfinity(o)));
                    for (int i = 0; i < 3; i++) for (int j = i + 1; j < 3; j++) Assert.GreaterOrEqual(System.Math.Abs(options[i] - options[j]), 0.25);
                    double add = System.Math.Round(s.speed + s.duration, 2);
                    if (System.Math.Abs(add - s.length) >= 0.25) Assert.IsTrue(options.Contains(add), "the v + t mistake is offered");
                }
            Object.DestroyImmediate(v);
        }

        [Test]
        public void ChosenLengthIsJudgedOnce()
        {
            var v = Variant(5f, new[] { 4f, 6f, 10f }, new[] { 1 });
            var r = new SkyBridgeRepairController();
            r.Begin(v.BuildSegments()[1], "L1-A", 3);
            Assert.IsNull(r.SubmitValue(6, 2), "stale attempt");
            Assert.IsTrue(r.SubmitValue(6, 3).correct);
            Assert.IsNull(r.SubmitValue(6.2, 3), "once only");
            Object.DestroyImmediate(v);
        }

        // ------------------------------------------------------------------ deck

        [Test]
        public void DeckIsUnseenFirstAndNeverRepeatsImmediately()
        {
            var ids = new[] { "A", "B", "C", "D" };
            for (int seed = 1; seed < 40; seed++)
            {
                var deck = new SkyBridgeVariantDeck(ids, seed);
                var first4 = Enumerable.Range(0, 4).Select(_ => deck.Next()).ToList();
                Assert.AreEqual("A", first4[0], "canonical first");
                CollectionAssert.AreEquivalent(ids, first4, "every variant once before any repeat");
                string last = first4[3];
                for (int i = 0; i < 30; i++) { var n = deck.Next(); Assert.AreNotEqual(last, n); last = n; }
            }
            var planned = new SkyBridgeVariantDeck(ids, 3);
            planned.SetPlannedOrder(new[] { "C", "X", "B" });
            Assert.AreEqual("C", planned.Next());
            Assert.AreEqual("B", planned.Next());
        }

        // ------------------------------------------------------------------ lives

        [Test]
        public void LifeSlotsFollowThePolicy()
        {
            var lives = new SkyBridgeLifeController();
            lives.NewSession();
            int s = lives.SessionId;
            Assert.AreEqual(0, lives.EarnedCount);
            Assert.IsTrue(lives.CanRecover);
            Assert.IsFalse(lives.TrySpend(s), "nothing earned yet");
            Assert.IsTrue(lives.TryEarn(0, s));
            Assert.IsFalse(lives.TryEarn(0, s), "earned once only");
            Assert.IsFalse(lives.TryEarn(1, s - 1), "stale session");
            Assert.IsTrue(lives.TrySpend(s));
            Assert.IsFalse(lives.TrySpend(s), "spent once only");
            Assert.AreEqual(SkyBridgeLifeSlotState.Spent, lives[0]);
            Assert.IsTrue(lives.MarkUnavailable(1, s));
            Assert.IsFalse(lives.TryEarn(1, s), "unavailable after a wrong answer");
            Assert.IsFalse(lives.CanRecover, "no third recovery");
            Assert.AreEqual(-1, lives.NextLockedSlot);
            lives.NewSession();
            Assert.AreEqual(SkyBridgeLifeSlotState.Locked, lives[0]);
            Assert.AreEqual(SkyBridgeLifeSlotState.Locked, lives[1]);
            Assert.IsFalse(lives.TrySpend(lives.SessionId));
        }

        static List<SkyBridgeQuestionDefinition> Bank(int n)
        {
            var list = new List<SkyBridgeQuestionDefinition>();
            for (int i = 1; i <= n; i++)
            {
                var q = ScriptableObject.CreateInstance<SkyBridgeQuestionDefinition>();
                q.questionId = "R" + i; q.prompt = "p" + i; q.correctAnswer = "right" + i; q.distractors = new[] { "w1_" + i, "w2_" + i }; q.feedback = "f";
                list.Add(q);
            }
            return list;
        }

        [Test]
        public void RecoveryQuestionsAreDistinctPerSessionAndSubmittedOnce()
        {
            var bank = Bank(8);
            var rq = new SkyBridgeRecoveryQuestionController(bank, 5);
            rq.NewSession(new[] { "R3", "R4" });
            var a = rq.Ask(0);
            Assert.IsTrue(a.question.questionId == "R3" || a.question.questionId == "R4", "preferred first");
            Assert.IsNull(rq.Submit(a.correctIndex, null), "stale question");
            Assert.AreEqual(true, rq.Submit(a.correctIndex, a));
            Assert.IsNull(rq.Submit(a.correctIndex, a), "duplicate");
            var b = rq.Ask(1);
            Assert.AreNotEqual(a.question.questionId, b.question.questionId);
            Assert.AreEqual(false, rq.Submit((b.correctIndex + 1) % 3, b));
            rq.NewSession(null);
            Assert.AreNotEqual(b.question.questionId, rq.Ask(0).question.questionId, "no immediate repeat across sessions");
            foreach (var q in bank) Object.DestroyImmediate(q);
        }

        // ------------------------------------------------------------------ final check and routing

        [Test]
        public void FinalQuizNeedsThreeAnswersAndScoresOnce()
        {
            var bank = Bank(3);
            var quiz = new SkyBridgeFinalQuizController(bank, 9);
            Assert.AreEqual(-1, quiz.Submit(), "nothing answered");
            quiz.Select(0, quiz[0].correctIndex);
            quiz.Select(1, quiz[1].correctIndex);
            Assert.IsFalse(quiz.AllAnswered);
            Assert.AreEqual(-1, quiz.Submit());
            quiz.Select(2, (quiz[2].correctIndex + 1) % 3);
            Assert.AreEqual(2, quiz.Submit());
            Assert.AreEqual(-1, quiz.Submit(), "once");
            Assert.AreEqual(0, quiz.OriginalAnswer(0));
            Assert.AreNotEqual(0, quiz.OriginalAnswer(2));
            quiz.Begin();
            Assert.IsFalse(quiz.AllAnswered, "answers cleared on a new attempt");
            Assert.Throws<System.ArgumentException>(() => new SkyBridgeFinalQuizController(Bank(2), 1));
            foreach (var q in bank) Object.DestroyImmediate(q);
        }

        [TestCase(3, SkyBridgeRoute.TopicComplete, -1)]
        [TestCase(2, SkyBridgeRoute.RepeatFromLevel2, 1)]
        [TestCase(1, SkyBridgeRoute.RepeatFromLevel1, 0)]
        [TestCase(0, SkyBridgeRoute.RepeatFromLevel1, 0)]
        public void ScoresRouteExactly(int score, SkyBridgeRoute route, int restartLevel)
        {
            Assert.AreEqual(route, SkyBridgeAssessmentRouter.Route(score));
            Assert.AreEqual(restartLevel, SkyBridgeAssessmentRouter.RestartLevelIndex(route));
        }

        // ------------------------------------------------------------------ states

        [Test]
        public void IllegalTransitionsAreRejected()
        {
            Assert.IsTrue(SkyBridgeStateTransitions.IsAllowed(SkyBridgeGameState.RepairInput, SkyBridgeGameState.Collapse));
            Assert.IsTrue(SkyBridgeStateTransitions.IsAllowed(SkyBridgeGameState.RepairInput, SkyBridgeGameState.Building));
            Assert.IsFalse(SkyBridgeStateTransitions.IsAllowed(SkyBridgeGameState.RepairInput, SkyBridgeGameState.Traversing), "no crossing an unbuilt gap");
            Assert.IsFalse(SkyBridgeStateTransitions.IsAllowed(SkyBridgeGameState.AtCheckpoint, SkyBridgeGameState.Traversing));
            Assert.IsFalse(SkyBridgeStateTransitions.IsAllowed(SkyBridgeGameState.Traversing, SkyBridgeGameState.Building));
            Assert.IsFalse(SkyBridgeStateTransitions.IsAllowed(SkyBridgeGameState.LevelBriefing, SkyBridgeGameState.SpendLife), "no spending outside failure recovery");
            Assert.IsFalse(SkyBridgeStateTransitions.IsAllowed(SkyBridgeGameState.Collapse, SkyBridgeGameState.RecoveryQuestion), "no question while falling");
            Assert.IsTrue(SkyBridgeStateTransitions.IsAllowed(SkyBridgeGameState.FailureFeedback, SkyBridgeGameState.RestartLevel));
            Assert.IsFalse(SkyBridgeStateTransitions.IsAllowed(SkyBridgeGameState.FinalQuiz, SkyBridgeGameState.RestartLevel));
        }
    }
}
