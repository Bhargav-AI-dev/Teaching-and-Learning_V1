// StgPlanTests: plans from the personalisation agent (Agent/tutor_agent/modules/speed_time_graph): parity with the
// agent's limits (rules.py) and bank, repairs, the variant order, the hint ladder and the failure codes.
using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace SpeedTimeGraphFree
{
    public class StgPlanTests
    {
        const string Root = "Assets/Game_Assets/Speed_Time_Graph_Assets/SpeedTimeGraphFree/";

        [Serializable] class PlanFile { public string planId; public int startLevel; public List<string> questionIds = new List<string>(); public List<StgPlanLevel> levels = new List<StgPlanLevel>(); }
        [Serializable] class BankQuestion { public string id, concept, prompt; public List<string> options = new List<string>(); public int correct; }
        [Serializable] class BankFile { public List<BankQuestion> questions = new List<BankQuestion>(); }

        static QuestionCatalog Catalog() => QuestionCatalog.Load(File.ReadAllText(Root + "Data/speed_time_free_questions.json"), s => JsonUtility.FromJson<QuestionCatalog>(s));

        static StgActivePlan Fixture(string name)
        {
            var f = JsonUtility.FromJson<PlanFile>(File.ReadAllText(Root + "Tests/Editor/Fixtures/" + name));
            return StgPlanRules.Sanitize(f.planId, f.startLevel, f.levels, f.questionIds);
        }

        static StgPlanLevel Level(int level, string[] variants, int runs = 3, int hintAfter = 2, string tip = "") =>
            new StgPlanLevel { level = level, variants = new List<string>(variants), runs = runs, hintAfter = hintAfter, tip = tip };

        [Test]
        public void AgentPlans_PassWithoutRepairs()
        {
            var a = Fixture("stg_plan_demo_a.json");
            CollectionAssert.IsEmpty(a.fixes, string.Join(" | ", a.fixes.ToArray()));
            CollectionAssert.AreEqual(new[] { 5, 5, 5 }, a.runs);
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, a.hintAfter);
            CollectionAssert.AreEqual(new[] { "height_is_speed", "slope_formula", "gate_and_zone" }, a.tips);
            CollectionAssert.AreEqual(new[] { 2, 3, 1, 0 }, a.order[1]);          // 2C 2D 2B 2A
            CollectionAssert.AreEqual(new[] { true, true, true }, a.wordingB);

            var b = Fixture("stg_plan_demo_b.json");
            CollectionAssert.IsEmpty(b.fixes, string.Join(" | ", b.fixes.ToArray()));
            CollectionAssert.AreEqual(new[] { 3, 3, 3 }, b.hintAfter);
            CollectionAssert.AreEqual(new[] { "", "", "" }, b.tips);
        }

        [Test]
        public void BadValues_AreRepaired()
        {
            var levels = new List<StgPlanLevel>
            {
                Level(0, new[] { "1A", "2B", "1A", "1E" }, runs: 9, hintAfter: -1, tip: "brake_slope"),
                Level(1, new[] { "2D", "2B" }, runs: 1, hintAfter: 5),
                Level(2, new[] { "3C" }),
                Level(2, new[] { "3A", "3B" }),
            };
            var a = StgPlanRules.Sanitize("t", 7, levels, new List<string> { "slope_b", "crossing_a", "crossing_b" });
            Assert.AreEqual(0, a.startLevel);
            Assert.IsFalse(a.HasOrder(1), "only 1A was valid: the game's own order");
            CollectionAssert.AreEqual(new[] { 3, 1 }, a.order[1]);
            Assert.IsFalse(a.HasOrder(3));
            CollectionAssert.AreEqual(new[] { 5, 2, 3 }, a.runs);
            CollectionAssert.AreEqual(new[] { 0, 3, 2 }, a.hintAfter);
            CollectionAssert.AreEqual(new[] { "", "", "" }, a.tips);
            CollectionAssert.AreEqual(new[] { true, false, true }, a.wordingB);   // area slot had crossing_a: wording A
            Assert.AreEqual(13, a.fixes.Count, string.Join(" | ", a.fixes.ToArray()));
        }

        [Test]
        public void Variants_FollowThePlanAndNeverRepeat()
        {
            var a = StgPlanRules.Sanitize("t", 0, new List<StgPlanLevel> { Level(0, new[] { "1C", "1A", "1D" }) }, null);
            var seen = new List<int>();
            int current = -1;
            for (int i = 0; i < 6; i++) { current = a.NextVariant(1, current); seen.Add(current); }
            CollectionAssert.AreEqual(new[] { 2, 0, 3, 2, 0, 3 }, seen);
            var b = StgPlanRules.Sanitize("t", 0, new List<StgPlanLevel> { Level(0, new[] { "1B", "1A" }) }, null);
            Assert.AreEqual(0, b.NextVariant(1, 1), "the first variant is skipped when it is the one just shown");
        }

        [Test]
        public void HintLadder_DefaultMatchesTheGame()
        {
            for (int runs = 0; runs <= 4; runs++)
                Assert.AreEqual(runs >= 3 ? 2 : runs >= 2 ? 1 : 0, StgPlanRules.HintLevel(runs, 2), "runs " + runs);
            Assert.AreEqual(1, StgPlanRules.HintLevel(0, 0));
            Assert.AreEqual(2, StgPlanRules.HintLevel(1, 0));
            Assert.AreEqual(0, StgPlanRules.HintLevel(2, 3));
        }

        [Test]
        public void EveryTip_HasText()
        {
            for (int q = 1; q <= 3; q++)
                foreach (var tip in StgPlanRules.Tips(q)) StringAssert.StartsWith("Tip: ", StgPlanRules.TipText(tip), tip);
            Assert.AreEqual("", StgPlanRules.TipText("hurry"));
        }

        [Test]
        public void Bank_MatchesTheGamesFinalCheck()
        {
            var catalog = Catalog();
            var bank = JsonUtility.FromJson<BankFile>(File.ReadAllText("StudentData/" + StgPlanRules.ModuleKey + "/question_bank.json"));
            Assert.AreEqual(6, bank.questions.Count);
            foreach (var q in bank.questions)
            {
                int slot = Array.IndexOf(StgPlanRules.Concepts, q.concept);
                bool b = q.id.EndsWith("_b");
                Assert.AreEqual(StgPlanRules.QuestionId(slot, b), q.id);
                var item = catalog.Item(slot, b);
                Assert.AreEqual(item.prompt, q.prompt, q.id);
                CollectionAssert.AreEqual(item.options, q.options, q.id);
                Assert.AreEqual(item.correct, q.correct, q.id);
            }
        }

        [Test]
        public void FailureCodes_NameTheFirstProblem()
        {
            var c = Catalog();
            var q1 = c.Variant(1, 0); var q2 = c.Variant(2, 0); var q3 = c.Variant(3, 0);
            GraphPoint[] P(params double[] tv) { var p = new GraphPoint[tv.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new GraphPoint(tv[2 * i], tv[2 * i + 1]); return p; }
            string Code(VariantData v, int lane, GraphPoint[] g) => QuestionRules.Evaluate(v.question, lane, v.lanes[lane], g, c.course).failureCode;

            Assert.AreEqual("", Code(q1, 0, q1.lanes[0].solution));
            Assert.AreEqual("too_few_points", Code(q1, 0, P(0, 0)));
            Assert.AreEqual("shape_mismatch", Code(q1, 0, P(0, 0, 4, 16, 8, 16, 12, 0)));
            // Questions 2 and 3 are speed stories too (2A: car steady 16 m/s, bike twice as fast; 3A: three stories).
            Assert.AreEqual("", Code(q2, 0, q2.lanes[0].solution));
            Assert.AreEqual("", Code(q2, 2, q2.lanes[2].solution));
            Assert.AreEqual("shape_mismatch", Code(q2, 2, P(0, 16, 8, 16, 10, 0)));
            Assert.AreEqual("", Code(q3, 0, q3.lanes[0].solution));
            Assert.AreEqual("shape_mismatch", Code(q3, 0, P(0, 0, 2, 16, 8, 16, 10, 0)));
            Assert.AreEqual("", Code(q3, 2, q3.lanes[2].solution));
        }
    }
}