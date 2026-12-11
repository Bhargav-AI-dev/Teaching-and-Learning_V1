using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    /// <summary>Plans from the personalisation agent (Agent/tutor_agent/modules/equations_of_motion): limits, wording,
    /// fallbacks and the classification of wrong answers the session log records.</summary>
    public sealed class EomPlanTests
    {
        static EomPlan ReadFixture(string name)
        {
            string path = Path.Combine(Application.dataPath, "Game_Assets/Equations_of_Motion/EquationsOfMotionVR/Tests/EditMode/Fixtures", name);
            return JsonUtility.FromJson<EomPlan>(File.ReadAllText(path));
        }

        static EomPlanProblem P(string id, string family, double u, double a, double t, double s = 0, string who = "")
        {
            return new EomPlanProblem { id = id, family = family, u = u, a = a, t = t, s = s, who = who };
        }

        [Test]
        public void DefaultWording_IsUnchanged()
        {
            var esc = EomDefaultContent.EscapeProblems();
            var gal = EomDefaultContent.GalleryProblems();
            Assert.AreEqual("A car starts from rest and accelerates uniformly at 2 m/s\u00b2 for 5 s. What is the final velocity?", esc[0].variants[0].text);
            Assert.AreEqual("A cyclist moving at 3 m/s accelerates uniformly at 2 m/s\u00b2 for 4 s. What is the final velocity?", esc[0].variants[1].text);
            Assert.AreEqual("A train moves in a straight line at 15 m/s for 4 s with zero acceleration. Taking forward as positive, what is its displacement?", esc[1].variants[0].text);
            Assert.AreEqual("Positive is upward. A ball is thrown up at +20 m/s with a constant acceleration of \u221210 m/s\u00b2. What is its velocity after 2 s?", esc[2].variants[0].text);
            Assert.AreEqual("u = 6 m/s, a = 2 m/s\u00b2, s = 16 m, moving forward the whole time. Find v without using time.", gal[2].variants[0].text);
            Assert.AreEqual("upward", esc[2].variants[0].positiveDirection);
            Assert.IsFalse(esc[2].variants[0].forwardContinues);
            Assert.IsTrue(gal[2].variants[0].forwardContinues);
            Assert.AreEqual(0.0, EomKinematicsMath.Solve(esc[2].variants[0]), 1e-9);
            Assert.AreEqual(60.0, EomKinematicsMath.Solve(esc[1].variants[0]), 1e-9);
            Assert.AreEqual(10.0, EomKinematicsMath.Solve(gal[2].variants[0]), 1e-9);
        }

        [Test]
        public void PlannedNumbers_WriteTheirOwnWording()
        {
            var p = EomProblemText.Make("x", EomProblemFamily.FinalVelocity, 4.5, 1.5, 3, 0, "A scooter");
            Assert.AreEqual("A scooter moving at 4.5 m/s accelerates uniformly at 1.5 m/s\u00b2 for 3 s. What is the final velocity?", p.text);
            Assert.AreEqual(9.0, EomKinematicsMath.Solve(p), 1e-9);
            var up = EomProblemText.Make("y", EomProblemFamily.UpwardMotion, 25, -10, 2.5, 0, "");
            Assert.AreEqual(0.0, EomKinematicsMath.Solve(up), 1e-9);
        }

        [TestCase("eom_plan_demo_a.json")]
        [TestCase("eom_plan_demo_b.json")]
        public void AgentPlansAreAcceptedWhole(string fixture)
        {
            var plan = ReadFixture(fixture);
            var a = EomPlanLoader.Sanitize(plan, EomDefaultContent.Questions());
            CollectionAssert.IsEmpty(a.fixes, string.Join(" | ", a.fixes.ToArray()));
            Assert.AreEqual(6, a.problems.Count, "every problem type planned");
            Assert.AreEqual(3, a.questionIds.Count);
            foreach (var kv in a.problems)
                foreach (var v in kv.Value)
                    Assert.DoesNotThrow(() => EomKinematicsMath.Solve(v), v.id);
        }

        [Test]
        public void StrugglingPlan_OpensTheSymbolCard_AndStartsUpwardEasy()
        {
            var a = EomPlanLoader.Sanitize(ReadFixture("eom_plan_demo_a.json"), EomDefaultContent.Questions());
            Assert.IsTrue(a.showSymbolCard);
            var up = a.problems[EomProblemFamily.UpwardMotion][0];
            Assert.AreEqual(20.0, up.u); Assert.AreEqual(1.0, up.t);
        }

        [Test]
        public void Validator_RejectsWhatThePlayCannotShow()
        {
            var e = new List<string>();
            Assert.IsTrue(EomPlanValidator.Validate(P("a", "FinalVelocity", 2, 3, 4, who: "A car"), e));
            Assert.IsFalse(EomPlanValidator.Validate(P("b", "FinalVelocity", 2, 2.3, 4, who: "A car"), e), "not a multiple of 0.5");
            Assert.IsFalse(EomPlanValidator.Validate(P("c", "FinalVelocity", 2, 3, 4, who: "A rocket"), e), "unknown wording");
            Assert.IsFalse(EomPlanValidator.Validate(P("d", "UpwardMotion", 20, -10, 2.5), e), "ball falling");
            Assert.IsTrue(EomPlanValidator.Validate(P("e", "UpwardMotion", 20, -10, 2), e), "ball at the top");
            Assert.IsFalse(EomPlanValidator.Validate(P("f", "ZeroAccelerationDisplacement", 10, 1, 3, who: "A bus"), e), "a must be 0");
            Assert.IsFalse(EomPlanValidator.Validate(P("g", "GalleryNoTimeVelocity", 6, 2, 0, 15), e), "not a perfect square");
            Assert.IsTrue(EomPlanValidator.Validate(P("h", "GalleryNoTimeVelocity", 6, 2, 0, 16), e));
            Assert.IsFalse(EomPlanValidator.Validate(P("i", "Teleport", 1, 1, 1), e));
        }

        [Test]
        public void TooFewPlayableProblems_KeepTheStandardOnes()
        {
            var plan = ReadFixture("eom_plan_demo_b.json");
            plan.escape.RemoveAll(p => p.family == "UpwardMotion" && p.id != plan.escape.Find(q => q.family == "UpwardMotion").id);
            plan.gallery.Find(p => p.family == "GalleryVelocity").a = 0.3;
            plan.questionIds = new List<string> { "Q-V-1", "Q-V-2", "Q-N-1" };
            var a = EomPlanLoader.Sanitize(plan, EomDefaultContent.Questions());
            Assert.IsFalse(a.problems.ContainsKey(EomProblemFamily.UpwardMotion), "one upward problem is not enough");
            Assert.IsTrue(a.problems.ContainsKey(EomProblemFamily.GalleryVelocity), "the other velocity rounds still play");
            Assert.IsNull(a.questionIds, "two Q-V questions: the standard draw");
            Assert.AreEqual(3, a.fixes.Count, string.Join(" | ", a.fixes.ToArray()));
        }

        [Test]
        public void Apply_CopiesTheConfig_AndPlaysInOrder()
        {
            var asset = EomGameConfig.CreateDefault();
            var a = EomPlanLoader.Sanitize(ReadFixture("eom_plan_demo_b.json"), asset.questions);
            var c = EomPlanLoader.Apply(asset, a);
            try
            {
                Assert.AreEqual("E-FV-1", asset.Escape(EomProblemFamily.FinalVelocity).variants[0].id, "the asset is untouched");
                var fv = c.Escape(EomProblemFamily.FinalVelocity);
                Assert.IsTrue(fv.ordered);
                Assert.AreEqual(fv.variants[1].id, fv.NextAfter(fv.variants[0].id));
                Assert.AreEqual(fv.variants[0].id, fv.NextAfter(fv.variants[fv.variants.Count - 1].id), "wraps round");
                Assert.IsFalse(asset.Escape(EomProblemFamily.FinalVelocity).ordered);
            }
            finally { Object.DestroyImmediate(c); Object.DestroyImmediate(asset); }
        }

        [Test]
        public void WrongAnswers_AreClassified()
        {
            var fv = EomProblemText.Make("fv", EomProblemFamily.FinalVelocity, 3, 2, 4, 0, "A car");    // v = 11
            var up = EomProblemText.Make("up", EomProblemFamily.UpwardMotion, 15, -10, 1, 0, "");      // v = 5
            Assert.AreEqual("forgot_u", EomEscapeController.Reason(fv, 8, 0, 0.05, 0.005));
            Assert.AreEqual("sign_error", EomEscapeController.Reason(fv, -11, 0, 0.05, 0.005));
            Assert.AreEqual("sign_error", EomEscapeController.Reason(up, -5, 0, 0.05, 0.005));
            Assert.AreEqual("wrong_equation", EomEscapeController.Reason(fv, 30, (int)EomEquationId.VelocityDisplacement, 0.05, 0.005));
            Assert.AreEqual("wrong_value", EomEscapeController.Reason(fv, 12, -1, 0.05, 0.005));
        }
        [Test]
        public void FinalCheck_EmptyOrUnknownPlannedList_DrawsFromTheBank()
        {
            var go = new GameObject("assessment");
            var cfg = ScriptableObject.CreateInstance<EomGameConfig>();
            try
            {
                cfg.EnsureContent();
                var a = go.AddComponent<EomFinalAssessmentController>();
                a.config = cfg;
                a.planned = new List<string>();   // what Unity serialization used to leave on a guest
                a.Begin(0);
                Assert.AreEqual(3, a.Questions.Count, "empty planned list falls back to the bank");

                a.planned = new List<string> { "Q-V-2", "Q-D-3", "Q-N-1" };
                a.Begin(0);
                CollectionAssert.AreEqual(new[] { "Q-V-2", "Q-D-3", "Q-N-1" }, a.Questions.ConvertAll(q => q.id));

                a.planned = new List<string> { "Q-V-2", "nope", "Q-N-1" };
                a.Begin(0);
                Assert.AreEqual(3, a.Questions.Count, "an unknown id falls back to the bank");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(cfg);
            }
        }
    }
}
