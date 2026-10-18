// LogicTests: EditMode unit tests for the pure game rules (SpeedMath, BeltKinematics, ScoreLedger, StarRating,
// LevelRules, QuestionBank, ColorBag, GameFlow). These back validation checks V-03 (math), V-08, V-09, V-10.
using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SpeedParcelSort.Tests
{
    public class SpeedMathTests
    {
        [TestCase(0.2, 10.00, 6.50, 0.90)]
        [TestCase(0.4, 5.00, 3.25, 0.90)]
        [TestCase(0.6, 3.33, 2.17, 0.90)]
        [TestCase(0.8, 2.50, 1.63, 1.20)]
        [TestCase(1.0, 2.00, 1.30, 1.50)]
        public void TeachingTable(double v, double tAB, double window, double spacing)
        {
            Assert.AreEqual(tAB, SpeedMath.Round2(SpeedMath.TravelTime(2, v)), 1e-9);
            Assert.AreEqual(window, SpeedMath.Round2(SpeedMath.CatchWindow(1.30, v)), 1e-9);
            Assert.AreEqual(spacing, SpeedMath.Spacing(v), 1e-9);
            Assert.AreEqual(v, SpeedMath.SpeedFrom(2, 2 / v), 1e-9);
        }

        [Test] public void CmToM() { Assert.AreEqual(0.25, SpeedMath.CmToM(25), 1e-12); }
    }

    public class BeltKinematicsTests
    {
        [Test]
        public void UniformMotionNoDrift()
        {
            foreach (var v in SpeedMath.Speeds)
            {
                double z = BeltKinematics.Z(8.1, v, 3.0, 3.0 + 60.0);
                Assert.AreEqual(8.1 - v * 60.0, z, 1e-9);
                Assert.AreEqual(2.0 / v, BeltKinematics.TimeToReach(4.5, 2.5, v), 1e-9);
            }
        }

        [Test]
        public void PrefillLattice()
        {
            var p = BeltKinematics.PrefillPositions(1.0);
            Assert.AreEqual(0.70, p[0], 1e-9);
            Assert.AreEqual(1.5, p[1] - p[0], 1e-9);
            Assert.LessOrEqual(p[p.Count - 1], 8.0 + 1e-9);
        }

        [Test]
        public void NextSpawnKeepsSpacing()
        {
            double s = 0.9, last = 7.9, d = 10;
            double next = BeltKinematics.NextSpawnDistance(last, s, d);
            // when the belt has moved so that D == next, the new parcel appears at SpawnZ and the last one at SpawnZ - s
            double moved = next - d;
            Assert.AreEqual(BeltKinematics.SpawnZ - s, last - moved, 1e-9);
        }
    }

    public class ScoreTests
    {
        [Test]
        public void ScoreRulesExact()
        {
            var l = new ScoreLedger();
            Assert.AreEqual(10, l.RegisterCorrect(0.4, 0).applied);
            Assert.AreEqual(15, l.RegisterCorrect(0.8, 1).applied);
            var third = l.RegisterCorrect(1.0, 1);           // streak 3 -> combo
            Assert.AreEqual(25, third.applied);
            Assert.AreEqual(50, l.Score);
            Assert.AreEqual(-5, l.RegisterWrong());
            Assert.AreEqual(0, l.Streak);
            Assert.AreEqual(-3, l.RegisterMissed());
            Assert.AreEqual(42, l.Score);
            Assert.AreEqual(20, l.RegisterTimeBonus(10.7));
            Assert.AreEqual(2, l.CorrectOnBelt(1));
        }

        [Test]
        public void ScoreNeverBelowZero()
        {
            var l = new ScoreLedger();
            l.RegisterWrong(); l.RegisterMissed();
            Assert.AreEqual(0, l.Score);
        }

        [Test]
        public void ComboEveryThird()
        {
            var l = new ScoreLedger();
            int combos = 0;
            for (int i = 0; i < 9; i++) if (l.RegisterCorrect(0.2, 0).combo > 0) combos++;
            Assert.AreEqual(3, combos);
        }

        [Test]
        public void Stars()
        {
            Assert.AreEqual(0, StarRating.FromLives(false, 5));
            Assert.AreEqual(3, StarRating.FromLives(true, 5));
            Assert.AreEqual(3, StarRating.FromLives(true, 4));
            Assert.AreEqual(2, StarRating.FromLives(true, 2));
            Assert.AreEqual(1, StarRating.FromLives(true, 1));
        }    }

    public class LevelRuleTests
    {
        [Test]
        public void SpeedButtonsAreMultiples()
        {
            CollectionAssert.AreEqual(new[] { 4, 8, 12, 16, 20 }, LevelRules.SpeedLabels(1));
            CollectionAssert.AreEqual(new[] { 3, 6, 9, 12, 15 }, LevelRules.SpeedLabels(2));
            CollectionAssert.AreEqual(new[] { 2, 4, 6, 8, 10 }, LevelRules.SpeedLabels(3));
            Assert.AreEqual(0.4, LevelRules.SpeedsMps(1)[0], 1e-9);
            Assert.AreEqual(1.5, LevelRules.SpeedsMps(2)[4], 1e-9);
            Assert.AreEqual(1.0, LevelRules.SpeedsMps(3)[4], 1e-9);
        }

        [Test]
        public void GoalsAndLives()
        {
            Assert.AreEqual(5, LevelRules.Spec(1).goal);
            Assert.AreEqual(8, LevelRules.Spec(2).goal);
            Assert.AreEqual(12, LevelRules.Spec(3).goal);
            var spec = LevelRules.Spec(1);
            var l = new ScoreLedger();
            Assert.AreEqual(RoundOutcome.Running, LevelRules.Evaluate(spec, l));
            for (int i = 0; i < 4; i++) l.RegisterMissed();
            Assert.AreEqual(1, LevelRules.LivesLeft(spec, l));
            Assert.AreEqual(RoundOutcome.Running, LevelRules.Evaluate(spec, l));
            for (int i = 0; i < 5; i++) l.RegisterCorrect(0.3, 0);
            Assert.AreEqual(RoundOutcome.OrderComplete, LevelRules.Evaluate(spec, l));
            Assert.IsTrue(LevelRules.Passed(spec, l));
            var l2 = new ScoreLedger();
            l2.RegisterWrong(); l2.RegisterWrong();
            Assert.AreEqual(RoundOutcome.Running, LevelRules.Evaluate(spec, l2), "wrong bin costs no life");
            for (int i = 0; i < 5; i++) l2.RegisterMissed();
            Assert.AreEqual(RoundOutcome.OutOfLives, LevelRules.Evaluate(spec, l2));
            Assert.IsFalse(LevelRules.Passed(spec, l2));
        }
    }
    public class QuestionTests
    {
        [Test]
        public void AnswersAreOfferedSpeedsAndDistinctHidden()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var qs = QuestionBank.BuildAttempt(seed);
                Assert.AreEqual(5, qs.Count);
                var hidden = new HashSet<double>();
                foreach (var q in qs)
                {
                    Assert.IsTrue(SpeedMath.IsOfferedSpeed(q.answer));
                    Assert.AreEqual(q.answer, q.distance / q.time, 1e-9);
                    if (q.kind == QuestionKind.Observation) Assert.IsTrue(hidden.Add(q.answer));
                }
                Assert.AreEqual(3, hidden.Count);
                Assert.AreEqual(QuestionKind.WordProblem, qs[1].kind);
                Assert.AreNotEqual(qs[1].text, qs[3].text);
            }
        }

        [Test]
        public void WordBankAnswers()
        {
            foreach (var w in QuestionBank.Words) Assert.IsTrue(SpeedMath.IsOfferedSpeed(w.d / w.t), w.text);
        }
    }

    public class ColorBagTests
    {
        [Test]
        public void TwoOfEachPerEightAndNoTripleRuns()
        {
            var bag = new ColorBag(1234);
            var seq = new List<ParcelColor>();
            for (int i = 0; i < 400; i++) seq.Add(bag.Next());
            for (int i = 2; i < seq.Count; i++)
                Assert.IsFalse(seq[i] == seq[i - 1] && seq[i] == seq[i - 2], "triple at " + i);
            var counts = new int[4];
            foreach (var c in seq) counts[(int)c]++;
            foreach (var n in counts) Assert.AreEqual(100, n, 6);
        }

        [Test]
        public void Seeded()
        {
            var a = new ColorBag(7); var b = new ColorBag(7);
            for (int i = 0; i < 50; i++) Assert.AreEqual(a.Next(), b.Next());
        }
    }

    public class GameFlowTests
    {
        [Test]
        public void FullPath()
        {
            var f = new GameFlow();
            Assert.IsTrue(f.Fire(FlowEvent.Booted));
            Assert.AreEqual(FlowState.L1Setup, f.State, "game starts straight in Level 1");
            Assert.IsTrue(f.Fire(FlowEvent.Menu));
            Assert.IsFalse(f.Fire(FlowEvent.SelectLevel2));
            Assert.IsTrue(f.Fire(FlowEvent.SelectLevel1));
            Assert.AreEqual(FlowState.L1Setup, f.State);
            for (int lv = 1; lv <= 3; lv++)
            {
                Assert.AreEqual(GameFlow.Setup(lv), f.State);
                Assert.IsTrue(f.Fire(FlowEvent.Start));
                Assert.IsTrue(f.Fire(FlowEvent.CountdownDone));
                Assert.AreEqual(GameFlow.Run(lv), f.State);
                Assert.IsTrue(f.Fire(FlowEvent.RoundOver));
                if (lv < 3) Assert.IsFalse(f.Fire(FlowEvent.Next));
                Assert.IsTrue(f.Fire(FlowEvent.Retry));
                Assert.AreEqual(GameFlow.Setup(lv), f.State);
                f.Fire(FlowEvent.Start); f.Fire(FlowEvent.CountdownDone); f.Fire(FlowEvent.RoundOver);
                f.Unlock(lv + 1);
                f.LastLevelPassed = true;
                Assert.IsTrue(f.Fire(FlowEvent.Next));
            }
            Assert.AreEqual(FlowState.FinalQuiz, f.State, "3 questions after the game");
            Assert.IsTrue(f.Fire(FlowEvent.QuizDone));
            Assert.AreEqual(FlowState.FinalResults, f.State);
            Assert.IsTrue(f.Fire(FlowEvent.Menu));
            Assert.AreEqual(FlowState.Welcome, f.State);
        }
    }
}