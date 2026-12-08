// SpeedPlanTests: plans from the personalisation agent (Agent/tutor_agent/modules/speed): parity with the agent's
// limits (rules.py), repairs, the planned goals, lives, tips and final questions, and booting into the start level.
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace SpeedParcelSort.Tests
{
    public sealed class SpeedPlanTests
    {
        static SpeedPlan Fixture(string name)
        {
            string path = Path.Combine(Application.dataPath, "Game_Assets/Speed/Tests/EditMode/Fixtures", name);
            return JsonUtility.FromJson<SpeedPlan>(File.ReadAllText(path));
        }

        static SpeedPlan Plan(params SpeedPlanLevel[] levels)
        {
            var p = new SpeedPlan { planId = "t", questionIds = new List<string> { "w1", "w4", "w3" } };
            p.levels.AddRange(levels);
            return p;
        }

        static SpeedPlanLevel Level(int level, int goal, int lives, string tip = "")
        {
            return new SpeedPlanLevel { level = level, goal = goal, lives = lives, tip = tip };
        }

        [Test]
        public void AgentPlans_PassWithoutRepairs()
        {
            var a = SpeedPlanLoader.Sanitize(Fixture("speed_plan_demo_a.json"));
            CollectionAssert.IsEmpty(a.fixes, string.Join(" | ", a.fixes.ToArray()));
            CollectionAssert.AreEqual(new[] { 3, 5, 8 }, a.goals);
            CollectionAssert.AreEqual(new[] { 7, 7, 7 }, a.lives);
            CollectionAssert.AreEqual(new[] { "slow_down", "slow_down", "colours" }, a.tips);
            CollectionAssert.AreEqual(new[] { 0, 2, 3 }, a.questions);   // w1, w3, w4
            Assert.AreEqual(1, a.startLevel);

            var b = SpeedPlanLoader.Sanitize(Fixture("speed_plan_demo_b.json"));
            CollectionAssert.IsEmpty(b.fixes, string.Join(" | ", b.fixes.ToArray()));
            CollectionAssert.AreEqual(new[] { 7, 10, 15 }, b.goals);
            CollectionAssert.AreEqual(new[] { "", "speed_up", "speed_up" }, b.tips);
        }

        [Test]
        public void OutOfRangeValues_AreClamped()
        {
            var a = SpeedPlanLoader.Sanitize(Plan(Level(0, 2, 9), Level(1, 13, 2), Level(2, 20, 5)));
            CollectionAssert.AreEqual(new[] { 3, 12, 16 }, a.goals);
            CollectionAssert.AreEqual(new[] { 7, 3, 5 }, a.lives);
            Assert.AreEqual(5, a.fixes.Count, string.Join(" | ", a.fixes.ToArray()));
        }

        [Test]
        public void UnknownTips_AreDropped()
        {
            var a = SpeedPlanLoader.Sanitize(Plan(Level(0, 5, 5, "colours"), Level(1, 8, 5, "hurry"), Level(2, 12, 5, "colours")));
            CollectionAssert.AreEqual(new[] { "", "", "colours" }, a.tips);   // Level 1 has one bin: no colour tip
            Assert.AreEqual(2, a.fixes.Count);
        }

        [Test]
        public void StartLevel_IsCheckedAndOneBased()
        {
            var p = Plan(Level(0, 5, 5), Level(1, 8, 5), Level(2, 12, 5));
            p.startLevel = 2;
            Assert.AreEqual(3, SpeedPlanLoader.Sanitize(p).startLevel);
            p.startLevel = 5;
            var a = SpeedPlanLoader.Sanitize(p);
            Assert.AreEqual(1, a.startLevel);
            Assert.AreEqual(1, a.fixes.Count);
        }

        [Test]
        public void Questions_NeedThreeDistinctKnownIds()
        {
            var p = Plan(Level(0, 5, 5), Level(1, 8, 5), Level(2, 12, 5));
            p.questionIds = new List<string> { "w7", "w7", "w9", "w2" };
            var a = SpeedPlanLoader.Sanitize(p);
            CollectionAssert.IsEmpty(a.questions);                         // only w7 and w2 left: random questions
            p.questionIds = new List<string> { "w7", "w2", "w5" };
            CollectionAssert.AreEqual(new[] { 6, 1, 4 }, SpeedPlanLoader.Sanitize(p).questions);
        }

        [Test]
        public void MissingLevels_KeepTheStandardValues()
        {
            var a = SpeedPlanLoader.Sanitize(Plan(Level(1, 6, 4, "colours")));
            var s1 = a.Spec(1); var s2 = a.Spec(2);
            Assert.AreEqual(5, s1.goal); Assert.AreEqual(5, s1.lives);
            Assert.AreEqual(6, s2.goal); Assert.AreEqual(4, s2.lives);
            Assert.AreEqual("colours", a.Tip(2));
            Assert.AreEqual("", a.Tip(1));
        }

        [Test]
        public void QuestionIds_MatchTheWordProblems()
        {
            Assert.AreEqual(QuestionBank.Words.Length, SpeedPlanLoader.QuestionIds.Length);
            for (int i = 0; i < QuestionBank.Words.Length; i++)
            {
                var w = QuestionBank.Words[i];
                bool decimals = w.d != System.Math.Floor(w.d) || w.t != System.Math.Floor(w.t);
                Assert.AreEqual(decimals ? "speed_decimals" : "speed_formula", SpeedPlanLoader.Concept(i), w.text);
            }
            foreach (var tip in new[] { "slow_down", "speed_up", "colours" }) Assert.IsNotEmpty(SpeedPlanLoader.TipText(tip));
        }

        [Test]
        public void Flow_BootsIntoTheStartLevel_WhenUnlocked()
        {
            var f = new GameFlow(1) { BootLevel = 3 };
            f.Fire(FlowEvent.Booted);
            Assert.AreEqual(FlowState.L1Setup, f.State, "Level 3 is not unlocked");
            var g = new GameFlow(1) { BootLevel = 2 };
            g.Unlock(2);
            g.Fire(FlowEvent.Booted);
            Assert.AreEqual(FlowState.L2Setup, g.State);
        }
    }
}