// RestMotionPlanTests: plans from the personalisation agent (Agent/tutor_agent/modules/rest_and_motion): parsing the
// agent's own files, repairs (parity with rules.py), the fallback to the game's defaults, the tier scenarios and the
// built-in question bank.
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.RestAndMotion.Tests
{
    public sealed class RestMotionPlanTests
    {
        static string FixturePath(string name) => Path.Combine(Application.dataPath, "Game_Assets/Rest_and_Motion/Tests/EditMode/Fixtures", name);

        static RestMotionPlan Fixture(string name) => JsonUtility.FromJson<RestMotionPlan>(File.ReadAllText(FixturePath(name)));

        static RestMotionPlan Plan(int t1, int t2, int t3, params string[] questions)
        {
            var p = new RestMotionPlan { planId = "t", questionIds = new List<string>(questions) };
            p.levels.Add(new RestMotionPlanLevel { level = 0, tier = t1 });
            p.levels.Add(new RestMotionPlanLevel { level = 1, tier = t2 });
            p.levels.Add(new RestMotionPlanLevel { level = 2, tier = t3 });
            return p;
        }

        // ---------------------------------------------------------------- parsing and repairs

        [Test]
        public void AgentPlans_ParseWithoutRepairs()
        {
            var a = RestMotionPlanLoader.Sanitize(Fixture("rest_and_motion_plan_demo_a.json"));
            CollectionAssert.IsEmpty(a.fixes, string.Join(" | ", a.fixes.ToArray()));
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, a.tiers);
            Assert.AreEqual(0, a.startLevel);
            Assert.AreEqual(3, a.questions.Count);
            StringAssert.StartsWith("demo-a-", a.planId);

            var c = RestMotionPlanLoader.Sanitize(Fixture("rest_and_motion_plan_demo_c.json"));
            CollectionAssert.IsEmpty(c.fixes, string.Join(" | ", c.fixes.ToArray()));
            CollectionAssert.AreEqual(new[] { 3, 2, 1 }, c.tiers);
            CollectionAssert.AreEqual(new[] { "rl_building", "rl_same_time", "rg_building" }, c.questions.ConvertAll(q => q.id));
        }

        [Test]
        public void OutOfRangeTiers_AreClamped()
        {
            var a = RestMotionPlanLoader.Sanitize(Plan(0, 5, 2, "rm_now", "rl_bus", "rg_both"));
            CollectionAssert.AreEqual(new[] { 1, 3, 2 }, a.tiers);
            Assert.AreEqual(2, a.fixes.Count, string.Join(" | ", a.fixes.ToArray()));
        }

        [Test]
        public void StartLevel_IsChecked()
        {
            var p = Plan(1, 1, 1, "rm_now", "rl_bus", "rg_both");
            p.startLevel = 2;
            Assert.AreEqual(2, RestMotionPlanLoader.Sanitize(p).startLevel);
            p.startLevel = 7;
            var a = RestMotionPlanLoader.Sanitize(p);
            Assert.AreEqual(0, a.startLevel);
            Assert.AreEqual(1, a.fixes.Count);
        }

        [Test]
        public void Questions_NeedThreeDistinctKnownIds()
        {
            var a = RestMotionPlanLoader.Sanitize(Plan(1, 1, 1, "rm_now", "rm_now", "nope", "rl_bus", "rg_both"));
            CollectionAssert.AreEqual(new[] { "rm_now", "rl_bus", "rg_both" }, a.questions.ConvertAll(q => q.id));
            Assert.AreEqual(2, a.fixes.Count);

            var b = RestMotionPlanLoader.Sanitize(Plan(1, 1, 1, "rm_now", "nope"));
            CollectionAssert.IsEmpty(b.questions);   // fewer than 3: no concept questions at all

            var c = RestMotionPlanLoader.Sanitize(Plan(2, 2, 2));
            CollectionAssert.IsEmpty(c.questions);
            CollectionAssert.IsEmpty(c.fixes);
        }

        [Test]
        public void MissingOrRepeatedLevels_KeepTheDefaults()
        {
            var p = new RestMotionPlan { planId = "t" };
            p.levels.Add(new RestMotionPlanLevel { level = 1, tier = 3 });
            p.levels.Add(new RestMotionPlanLevel { level = 1, tier = 2 });
            p.levels.Add(new RestMotionPlanLevel { level = 9, tier = 2 });
            var a = RestMotionPlanLoader.Sanitize(p);
            CollectionAssert.AreEqual(new[] { 1, 3, 1 }, a.tiers);
            Assert.AreEqual(2, a.fixes.Count);
        }

        // ---------------------------------------------------------------- fallback to the game's defaults

        [Test]
        public void Default_IsTheGameWithoutAPlan()
        {
            var d = RestMotionActivePlan.Default();
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, d.tiers);
            Assert.AreEqual(0, d.startLevel);
            CollectionAssert.IsEmpty(d.questions);
            Assert.AreEqual("", d.planId);
        }

        [Test]
        public void Load_ReturnsNullForGuestsMissingOtherModuleAndBrokenPlans()
        {
            string previous = StudentDataStore.Root;
            string root = Path.Combine(Path.GetTempPath(), "ram_plan_tests_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                StudentDataStore.Root = root;
                var who = new RosterEntry { id = "s1", name = "S1" };
                Assert.IsNull(RestMotionPlanLoader.Load(null), "guest");
                Assert.IsNull(RestMotionPlanLoader.Load(who), "no plan file");

                string path = StudentDataStore.PlanPath("s1", RestMotionPlanLoader.ModuleKey);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, "{ not json");
                Assert.IsNull(RestMotionPlanLoader.Load(who), "broken file");

                var other = Fixture("rest_and_motion_plan_demo_c.json");
                other.module = "speed";
                File.WriteAllText(path, JsonUtility.ToJson(other));
                Assert.IsNull(RestMotionPlanLoader.Load(who), "another module's plan");

                File.Copy(FixturePath("rest_and_motion_plan_demo_c.json"), path, true);
                var loaded = RestMotionPlanLoader.Load(who);
                Assert.IsNotNull(loaded);
                CollectionAssert.AreEqual(new[] { 3, 2, 1 }, loaded.tiers);
            }
            finally
            {
                StudentDataStore.Root = previous;
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        // ---------------------------------------------------------------- tiers

        [Test]
        public void Tier1_KeepsTheOriginalCodesAndVariants()
        {
            Assert.AreEqual("lift_b", RestMotionRules.VariantId(0, 1, 0, true));
            Assert.AreEqual("ride", RestMotionRules.VariantId(1, 1, 0, false));
            Assert.AreEqual("fall", RestMotionRules.VariantId(2, 1, 0, false));
            Assert.AreEqual("picked_still_lift", RestMotionRules.WrongReason(0, 1, 0, 1, false));
            Assert.AreEqual("", RestMotionRules.WrongReason(0, 1, 0, 1, true));
            Assert.AreEqual("moving_with_lift", RestMotionRules.WrongReason(1, 1, 0, 1, false));
            Assert.AreEqual("lift_only", RestMotionRules.WrongReason(2, 1, 0, 0, false));
            Assert.AreEqual("person_only", RestMotionRules.WrongReason(2, 1, 0, 1, false));
            Assert.AreEqual("", RestMotionRules.WrongReason(2, 1, 0, 2, false));
            Assert.AreEqual(0, RestMotionRules.PickFrame(1, 1, n => 1));
            Assert.AreEqual(0, RestMotionRules.PickFrame(2, 1, n => 1));
        }

        [Test]
        public void HigherTiers_ChangeTheReferenceAndTheCodes()
        {
            Assert.AreEqual(1, RestMotionRules.PickFrame(1, 2, n => 0));
            Assert.AreEqual(1, RestMotionRules.PickFrame(2, 3, n => 1));
            Assert.AreEqual(0, RestMotionRules.PickFrame(2, 3, n => 0));
            Assert.AreEqual(0, RestMotionRules.PickFrame(0, 3, n => 1));
            Assert.AreEqual("ride_building", RestMotionRules.VariantId(1, 2, 1, false));
            Assert.AreEqual("fall_lift", RestMotionRules.VariantId(2, 2, 1, false));
            Assert.AreEqual("short_a", RestMotionRules.VariantId(0, 2, 0, false));
            Assert.AreEqual("stop_b", RestMotionRules.VariantId(0, 3, 0, true));
            Assert.AreEqual(1, RestMotionRules.RightAnswer(1, 1, false));
            Assert.AreEqual(1, RestMotionRules.RightAnswer(2, 1, false));
            Assert.AreEqual("picked_stopped_lift", RestMotionRules.WrongReason(0, 3, 0, 0, true));
            Assert.AreEqual("still_relative_to_building", RestMotionRules.WrongReason(1, 2, 1, 0, false));
            Assert.AreEqual("person_moves_in_lift", RestMotionRules.WrongReason(2, 2, 1, 0, false));
            Assert.AreEqual("nothing_moved", RestMotionRules.WrongReason(2, 2, 1, 2, false));
            Assert.AreNotEqual(RestMotionRules.Prompt(1, 1, 0, 0), RestMotionRules.Prompt(1, 2, 1, 0));
            StringAssert.Contains("BUILDING", RestMotionRules.Prompt(1, 2, 1, 0));
            StringAssert.Contains("NOW", RestMotionRules.Prompt(0, 3, 0, 0));
            CollectionAssert.AreEqual(new[] { "THE PERSON", "THE BUILDING", "NOTHING" }, RestMotionRules.Captions(2, 1, 1, 0));
            CollectionAssert.AreEqual(new[] { "0 m", "4 FLOORS" }, RestMotionRules.Captions(1, 1, 2, 4));
        }

        [Test]
        public void LiftMotion_PerTier()
        {
            const float travel = 22.4f;
            RestMotionRules.LiftHeights(1, 5f, travel, out float m1, out float o1);
            float s = 0.5f * 0.5f * (3f - 2f * 0.5f);
            Assert.AreEqual(s * travel, m1, 1e-4f, "tier 1 = the original rise");
            Assert.AreEqual(0f, o1);
            RestMotionRules.LiftHeights(2, 10f, travel, out float m2, out float o2);
            Assert.AreEqual(travel * 2f / 7f, m2, 1e-3f, "tier 2 peaks 2 floors up");
            Assert.AreEqual(0f, o2);
            RestMotionRules.LiftHeights(3, 1f, travel, out _, out float hop);
            RestMotionRules.LiftHeights(3, 3f, travel, out _, out float o3a);
            RestMotionRules.LiftHeights(3, RestMotionRules.WatchSeconds(3), travel, out float m3, out float o3b);
            Assert.Greater(hop, 0f);
            Assert.AreEqual(RestMotionRules.FloorHeight, o3a, 1e-4f, "the decoy stops one floor up");
            Assert.AreEqual(o3a, o3b, 1e-5f, "and stays at rest when the question appears");
            Assert.Greater(m3, o3b, "the other lift is still rising then");
        }

        // ---------------------------------------------------------------- the built-in bank

        [Test]
        public void Bank_EveryQuestionFitsThePopup()
        {
            var concepts = new[] { "rest_or_motion", "relative_to_lift", "relative_to_ground" };
            var ids = new HashSet<string>();
            foreach (var q in RestMotionQuestionBank.All)
            {
                Assert.IsTrue(ids.Add(q.id), "duplicate " + q.id);
                Assert.AreEqual(3, q.options.Length, q.id);
                Assert.That(q.correct, Is.InRange(0, 2), q.id);
                Assert.That(q.difficulty, Is.InRange(1, 3), q.id);
                CollectionAssert.Contains(concepts, q.concept, q.id);
                foreach (var o in q.options) Assert.LessOrEqual(o.Length, 15, q.id + ": " + o);
                Assert.AreSame(q, RestMotionQuestionBank.Find(q.id));
            }
            Assert.IsNull(RestMotionQuestionBank.Find("nope"));
            Assert.IsNull(RestMotionQuestionBank.Find(null));
        }
    }
}
