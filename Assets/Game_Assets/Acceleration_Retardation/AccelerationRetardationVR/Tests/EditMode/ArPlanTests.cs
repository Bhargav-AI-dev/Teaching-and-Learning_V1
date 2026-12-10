using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.Tests
{
    /// <summary>Plans from the personalisation agent (Agent/tutor_agent/modules/acceleration_retardation): parity with
    /// the agent's limits, repairs, the planned mission order, the rescue-question kinds and the card tips.</summary>
    public sealed class ArPlanTests
    {
        const string CatalogPath = "Assets/Game_Assets/Acceleration_Retardation/AccelerationRetardationVR/Data/ArMissionCatalog.asset";

        static ArPlan Fixture(string name)
        {
            string path = Path.Combine(Application.dataPath, "Game_Assets/Acceleration_Retardation/AccelerationRetardationVR/Tests/EditMode/Fixtures", name);
            return JsonUtility.FromJson<ArPlan>(File.ReadAllText(path));
        }

        static ArRocketMissionCatalog Catalog()
        {
            var c = AssetDatabase.LoadAssetAtPath<ArRocketMissionCatalog>(CatalogPath);
            Assert.IsNotNull(c, "catalog asset");
            return c;
        }

        static ArPlan Plan(params ArPlanLevel[] levels)
        {
            var p = new ArPlan { planId = "t", questionIds = new List<string>(ArPlanLoader.QuestionIds) };
            p.levels.AddRange(levels);
            return p;
        }

        static ArPlanLevel Level(int level, string tip, params string[] ids)
        {
            return new ArPlanLevel { level = level, tip = tip, variants = new List<string>(ids) };
        }

        [Test]
        public void MissionIds_MatchTheAgent()
        {
            var ids = ArPlanLoader.MissionIds(Catalog());
            CollectionAssert.AreEqual(new[] { "1A", "1B", "1C", "1D", "1E", "1F" }, ids[0]);
            CollectionAssert.AreEqual(new[] { "2A", "2B", "2C", "2D" }, ids[1]);
            CollectionAssert.AreEqual(new[] { "3A", "3B", "3C", "3D" }, ids[2]);
        }

        [Test]
        public void AgentPlans_PassWithoutRepairs()
        {
            var ids = ArPlanLoader.MissionIds(Catalog());
            var a = ArPlanLoader.Sanitize(Fixture("ar_plan_demo_a.json"), ids);
            CollectionAssert.IsEmpty(a.fixes);
            Assert.AreEqual(1, a.startLevel);
            CollectionAssert.AreEqual(new[] { "1D", "1A", "1B", "1C", "1E", "1F" }, a.levels[0].variants);
            CollectionAssert.AreEqual(new[] { "half", "climb", "brake_early" }, new[] { a.levels[0].tip, a.levels[1].tip, a.levels[2].tip });
            CollectionAssert.AreEqual(new[] { 1, 0, 2 }, a.questionKinds);    // rescue_average first
            var b = ArPlanLoader.Sanitize(Fixture("ar_plan_demo_b.json"), ids);
            CollectionAssert.IsEmpty(b.fixes);
            Assert.AreEqual("1F", b.levels[0].variants[0]);
            Assert.IsNull(ArPlanLoader.TipText(b.levels[2].tip));
        }

        [Test]
        public void Sanitize_RepairsWhatTheAgentWouldReject()
        {
            var ids = ArPlanLoader.MissionIds(Catalog());
            var p = Plan(Level(0, "climb", "1A", "1G", "1A", "1B"), Level(1, "", "2A"), Level(2, "align", "3C", "3A"));
            p.startLevel = 5;
            p.questionIds = new List<string> { "rescue_distance", "rescue_distance", "quiz_x" };
            var a = ArPlanLoader.Sanitize(p, ids);
            CollectionAssert.AreEqual(new[] { "1A", "1B" }, a.levels[0].variants);
            Assert.AreEqual("", a.levels[0].tip, "Level 2's tip on Level 1");
            CollectionAssert.IsEmpty(a.levels[1].variants, "one mission: play the standard ones");
            Assert.AreEqual("align", a.levels[2].tip);
            Assert.AreEqual(1, a.startLevel);
            CollectionAssert.AreEqual(new[] { 2, 0, 1 }, a.questionKinds);
            Assert.That(a.fixes, Has.Some.Contains("dropped mission 1G"));
            Assert.That(a.fixes, Has.Some.Contains("fewer than 2 missions"));
        }

        [Test]
        public void Picker_PlaysThePlannedOrder_NeverTheSameTwiceInARow()
        {
            using (var data = new ArTestData())
            {
                var ids = ArPlanLoader.MissionIds(data.Catalog);
                var plan = ArPlanLoader.Sanitize(Plan(Level(0, "", "1C", "1A"), Level(1, "", "2D", "2B", "2A"), Level(2, "", "3B", "3A")), ids);
                var picker = new ArMissionPicker(3) { plan = plan };
                var seen = new List<string>();
                for (int i = 0; i < 4; i++) seen.Add(picker.Next(data.L1).variantId);
                CollectionAssert.AreEqual(new[] { "1C", "1A", "1C", "1A" }, seen);
                Assert.AreEqual("2D", picker.Next(data.L2).variantId);
                Assert.AreEqual("2B", picker.Next(data.L2).variantId);
                var guest = new ArMissionPicker(3);
                Assert.IsNotNull(guest.Next(data.L1), "no plan: the seeded picker");
            }
        }

        [Test]
        public void RescueQuestions_FollowThePlannedKinds()
        {
            var plan = new ArActivePlan();
            plan.questionKinds.AddRange(new[] { 1, 2, 0 });
            var picker = new ArMissionPicker(9) { plan = plan };
            var kinds = new List<int>();
            for (int i = 0; i < 4; i++) kinds.Add(picker.NextQuestion().Kind);
            CollectionAssert.AreEqual(new[] { 1, 2, 0, 1 }, kinds);
            for (int seed = 1; seed < 60; seed++)
            {
                var random = ArRescueQuestionBank.Create(seed);
                var fixedKind = ArRescueQuestionBank.Create(seed, random.Kind);
                Assert.AreEqual(random.Prompt, fixedKind.Prompt, "same numbers as the random question of that kind");
                Assert.AreEqual(random.CorrectIndex, fixedKind.CorrectIndex);
                for (int k = 0; k < 3; k++) Assert.AreEqual(k, ArRescueQuestionBank.Create(seed, k).Kind);
            }
            Assert.AreEqual("rescue_average", ArPlanLoader.QuestionId(1));
            Assert.AreEqual("uniform_acceleration", ArPlanLoader.Concept(1));
        }

        [Test]
        public void Tips_HaveTextAndReplaceTheMassNote()
        {
            for (int level = 1; level <= 3; level++)
                foreach (var tip in ArPlanLoader.Tips(level)) Assert.IsNotNull(ArPlanLoader.TipText(tip), tip);
            Assert.IsNull(ArPlanLoader.TipText(""));
            using (var data = new ArTestData())
            {
                var v = data.L1.variants[0];
                string tip = ArPlanLoader.TipText("half");
                string plain = ArFreePlayFeedback.MissionCardBody(v);
                string tipped = ArFreePlayFeedback.MissionCardBody(v, tip);
                StringAssert.Contains(ArFreePlayFeedback.MassNote, plain);
                StringAssert.DoesNotContain(ArFreePlayFeedback.MassNote, tipped);
                StringAssert.Contains(tip, tipped);
                Assert.AreEqual(plain.Split('\n').Length, tipped.Split('\n').Length, "the card keeps its line count");
                StringAssert.StartsWith("<color", ArFreePlayFeedback.HoverBody(data.L2.variants[0], ArPlanLoader.TipText("climb")));
            }
        }

        [Test]
        public void Reasons_MatchTheAgent()
        {
            Assert.AreEqual("fell_short", ArPlanLoader.Reason(ArMissionKind.Acceleration, ArMissionOutcome.FellShort));
            Assert.AreEqual("overshot", ArPlanLoader.Reason(ArMissionKind.Acceleration, ArMissionOutcome.Overshot));
            Assert.AreEqual("wrong_climb_speed", ArPlanLoader.Reason(ArMissionKind.Cruise, ArMissionOutcome.AlertTimeout));
            Assert.AreEqual("wrong_climb_speed", ArPlanLoader.Reason(ArMissionKind.Cruise, ArMissionOutcome.Rescued));
            Assert.AreEqual("braked_too_late", ArPlanLoader.Reason(ArMissionKind.Landing, ArMissionOutcome.BrakedTooLate));
            Assert.AreEqual("stopped_above_pad", ArPlanLoader.Reason(ArMissionKind.Landing, ArMissionOutcome.StoppedAbovePad));
            Assert.AreEqual("hard_impact", ArPlanLoader.Reason(ArMissionKind.Landing, ArMissionOutcome.HardImpact));
            Assert.AreEqual("off_pad", ArPlanLoader.Reason(ArMissionKind.Landing, ArMissionOutcome.OffPad));
            Assert.AreEqual("tilt_exceeded", ArPlanLoader.Reason(ArMissionKind.Landing, ArMissionOutcome.TiltExceeded));
            Assert.AreEqual("timeout", ArPlanLoader.Reason(ArMissionKind.Landing, ArMissionOutcome.Timeout));
        }

        [Test]
        public void ChanceTracker_StartsAtThePlannedLevel()
        {
            var c = new ArChanceTracker();
            c.StartAt(3);
            Assert.AreEqual(3, c.Level);
            c.RegisterFailure(); c.RegisterFailure();
            c.BlastAndReturnToLevelOne();
            Assert.AreEqual(1, c.Level, "losing both chances still returns to Level 1");
            c.StartAt(9);
            Assert.AreEqual(3, c.Level);
        }
    }
}