using System.Collections.Generic;
using NUnit.Framework;

namespace DistanceDisplacement.NumberSmash.Tests
{
    /// <summary>
    /// The tutor agent's plan (NSPlan / NSPlanLoader, the C# copy of the agent's rules.py): parsing plan.json as the agent
    /// writes it, the checks that repair a bad plan, the fallback to the default lesson, and how a plan builds each level.
    /// </summary>
    public class NSPlanTests
    {
        // the shape tutor_agent writes (DDPlan.stamped_json), trimmed
        const string AgentPlan = @"{
  ""schema"": 1, ""module"": ""distance_displacement"", ""planId"": ""student_05-20261203T150000"", ""studentId"": ""student_05"",
  ""startLevel"": 0, ""questionIds"": [""l1_c_three_legs"", ""l2_c_direction"", ""l3_c_equal""],
  ""rationale"": ""r"", ""teacherNote"": ""n"", ""source"": ""heuristic"", ""agentHash"": ""0123456789abcdef"",
  ""levels"": [
    { ""level"": 0, ""tier"": 2, ""walks"": [""l1_walk_2""], ""questions"": [""l1_q_distance_2""] },
    { ""level"": 1, ""tier"": 1, ""walks"": [""l2_walk""], ""questions"": [""l2_q_displacement""] },
    { ""level"": 2, ""tier"": 3, ""walks"": [""l3_walk_3""], ""questions"": [""l3_q_distance_3"", ""l3_q_displacement_3""] }
  ]
}";

        static NSQuestionBank Bank() { return NSQuestionBank.Defaults(); }

        [Test]
        public void AgentPlanIsReadAsWritten()
        {
            var p = NSPlanLoader.FromJson(AgentPlan, Bank());
            Assert.IsEmpty(p.fixes, string.Join(" | ", p.fixes));
            Assert.AreEqual("student_05-20261203T150000", p.planId);
            Assert.AreEqual("heuristic", p.source);
            CollectionAssert.AreEqual(new[] { 2, 1, 3 }, p.tiers);
            CollectionAssert.AreEqual(new[] { "l1_c_three_legs", "l2_c_direction", "l3_c_equal" }, p.conceptQuestions);
            Assert.AreEqual(0, p.startLevel);

            var l1 = p.Level(1);
            Assert.AreEqual(2, l1.Tier);
            Assert.AreEqual("l1_walk_2", l1.VariantId);
            CollectionAssert.AreEqual(new[] { "l1_q_distance_2", "l1_c_three_legs" }, new List<string>(l1.QuestionIds()));
            var l3 = p.Level(3);
            Assert.AreEqual("l3_walk_3", l3.VariantId);
            CollectionAssert.AreEqual(new[] { "l3_q_distance_3", "l3_q_displacement_3", "l3_c_equal" }, new List<string>(l3.QuestionIds()));
            var a = new NSAssessment(Bank(), l3.QuestionIds());
            Assert.AreEqual(3, a.Count, "every question of the planned level is in the bank");
        }

        [Test]
        public void NoPlanOrBadJsonPlaysTheDefaultLesson()
        {
            foreach (var text in new[] { null, "", "not json {", "[]" })
            {
                var p = NSPlanLoader.FromJson(text, Bank());
                Assert.IsTrue(p.IsDefault, "'" + text + "'");
                CollectionAssert.AreEqual(new[] { 1, 1, 1 }, p.tiers);
                CollectionAssert.AreEqual(new[] { "l1_q_back", "l2_q_lap", "l3_q_rule" }, p.conceptQuestions);
            }
            Assert.IsTrue(NSPlanLoader.Load(null, Bank()).IsDefault, "a guest plays the default lesson");
            var def = NSActivePlan.Default().Level(3);
            Assert.AreEqual("l3_far+l3_lap", def.VariantId, "the default is the original lesson");
            CollectionAssert.AreEqual(new[] { "l3_q_far_distance", "l3_q_far_displacement", "l3_q_lap_distance", "l3_q_lap_displacement", "l3_q_rule" },
                new List<string>(def.QuestionIds()));
        }

        [Test]
        public void BadValuesAreRepaired()
        {
            var plan = new NSPlan { planId = "x", startLevel = 7 };
            plan.levels.Add(new NSPlanLevel { level = 0, tier = 5 });
            plan.levels.Add(new NSPlanLevel { level = 1, tier = 0 });
            plan.levels.Add(new NSPlanLevel { level = 1, tier = 2 });                     // repeated
            plan.levels.Add(new NSPlanLevel { level = 9, tier = 2 });                     // unknown
            plan.levels.Add(new NSPlanLevel { level = 2, tier = 2, walks = new List<string> { "l3_walk_3" }, questions = new List<string> { "l3_q_rule" } });
            plan.questionIds = new List<string> { "l2_q_lap", "l2_q_displacement", "nope" };
            var p = NSPlanLoader.Sanitize(plan, Bank());
            Assert.AreEqual(0, p.startLevel, "startLevel 7 -> 0");
            CollectionAssert.AreEqual(new[] { 3, 1, 2 }, p.tiers, "tiers clamped to 1-3; the tier wins over its walks");
            CollectionAssert.AreEqual(new[] { "l1_q_back", "l2_q_lap", "l3_q_rule" }, p.conceptQuestions,
                "a Level 2 question at Level 1, a measurement question and an unknown id fall back to the defaults");
            Assert.AreEqual("l3_walk_2", p.Level(3).VariantId);
            string all = string.Join(" | ", p.fixes);
            StringAssert.Contains("tier 5 -> 3", all);
            StringAssert.Contains("tier 0 -> 1", all);
            StringAssert.Contains("repeated level", all);
            StringAssert.Contains("are not tier 2's", all);
            StringAssert.Contains("concept question nope", all);
        }

        [Test]
        public void ShortQuestionListKeepsTheRest()
        {
            var plan = new NSPlan { planId = "x" };
            plan.questionIds = new List<string> { "l1_c_odometer" };
            var p = NSPlanLoader.Sanitize(plan, Bank());
            CollectionAssert.AreEqual(new[] { "l1_c_odometer", "l2_q_lap", "l3_q_rule" }, p.conceptQuestions);
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, p.tiers, "no levels: tier 1 everywhere");
        }

        [Test]
        public void ConceptPoolsAndTiers()
        {
            var bank = Bank();
            for (int l = 1; l <= NSLevelData.LevelCount; l++)
            {
                var diffs = new List<int>();
                foreach (var q in bank.Questions) if (NSPlanLoader.IsConceptQuestion(bank, q.id, l)) diffs.Add(q.difficulty);
                diffs.Sort();
                CollectionAssert.AreEqual(new[] { 1, 2, 3 }, diffs, "Level " + l + ": one concept question per difficulty");
                var seen = new HashSet<string>();
                for (int t = 1; t <= NSLevelData.TierCount; t++)
                {
                    var def = NSLevelData.Level(l, t, null);
                    Assert.AreEqual(t, def.Tier);
                    Assert.IsTrue(seen.Add(def.VariantId), "a different walk per tier");
                    foreach (var p in def.Parts) Assert.AreEqual(t, NSLevelData.TierOf(p.Walk.Id));
                    foreach (var id in def.MeasurementQuestionIds())
                    {
                        Assert.AreEqual(t, bank.Get(id).difficulty, id + ": difficulty = tier");
                        Assert.IsFalse(NSPlanLoader.IsConceptQuestion(bank, id, l), id + " is a measurement question");
                    }
                }
            }
            Assert.AreEqual(1, NSLevelData.Level(1, 0, null).Tier, "tier clamped");
            Assert.AreEqual(3, NSLevelData.Level(1, 9, "").Tier);
            Assert.AreEqual("l1_q_back", NSLevelData.Level(1, 9, "").ConceptQuestion);
        }
    }
}
