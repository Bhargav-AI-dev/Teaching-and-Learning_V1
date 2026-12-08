using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TeachingAndLearning.StudentData;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR.Tests
{
    /// <summary>Plans written by the agent (Agent/tutor_agent/modules/velocity) and the game's checks of them.</summary>
    public sealed class VelocityPlanTests
    {
        const string Root = "Assets/Game_Assets/Velocity/TrainVelocityVR/";
        static readonly string[] Definitions = { "Level01_SameDirection", "Level02_DifferentDirections", "Level03_OppositeDirections" };

        static IList<VelocityLevelVariant>[] Curated()
        {
            var c = new IList<VelocityLevelVariant>[3];
            for (int i = 0; i < 3; i++)
                c[i] = AssetDatabase.LoadAssetAtPath<VelocityLevelDefinition>(Root + "Data/LevelDefinitions/" + Definitions[i] + ".asset").variants;
            return c;
        }

        static VelocityPlanVariant FromAsset(VelocityLevelVariant a, int level)
        {
            return new VelocityPlanVariant
            {
                id = a.variantId, level = level, @base = a.variantId, difficulty = a.difficulty, railIndexA = a.railIndexA, railIndexB = a.railIndexB,
                startDistanceA = a.startDistanceA, startDistanceB = a.startDistanceB, initialSpeedA = a.initialSpeedA, initialSpeedB = a.initialSpeedB,
                timeLimitSeconds = a.timeLimitSeconds, checkpointCentre = a.checkpointCentre, dangerCentre = a.dangerCentre,
                dangerHalfWidth = a.dangerHalfWidth, sceneryLayout = a.sceneryLayout,
            };
        }

        static VelocityPlan ReadFixture(string name)
        {
            string path = Path.Combine(Application.dataPath, "Game_Assets/Velocity/TrainVelocityVR/Tests/EditMode/Fixtures", name);
            return JsonUtility.FromJson<VelocityPlan>(File.ReadAllText(path));
        }

        static void Release(VelocityActivePlan p)
        {
            foreach (var list in p.variants) if (list != null) foreach (var v in list) VelocityPlanLoader.Release(v);
        }

        [Test]
        public void EveryCuratedVariantPassesThePlanLimits()
        {
            var c = Curated();
            for (int level = 0; level < 3; level++)
                foreach (var a in c[level])
                {
                    var errors = new List<string>();
                    Assert.IsTrue(VelocityPlanValidator.Validate(FromAsset(a, level), errors), a.variantId + ": " + string.Join(", ", errors));
                }
        }

        [TestCase("velocity_plan_demo_a.json")]
        [TestCase("velocity_plan_demo_b.json")]
        public void AgentPlansAreAcceptedWhole(string fixture)
        {
            var plan = ReadFixture(fixture);
            var active = VelocityPlanLoader.Sanitize(plan, Curated());
            try
            {
                Assert.IsEmpty(active.fixes, string.Join(" | ", active.fixes));
                for (int i = 0; i < 3; i++)
                {
                    Assert.IsNotNull(active.variants[i], "level " + (i + 1));
                    Assert.AreEqual(plan.levels[i].variants.Count, active.variants[i].Count);
                    Assert.AreEqual(plan.levels[i].successesRequired, active.successesRequired[i]);
                }
            }
            finally { Release(active); }
        }

        [Test]
        public void PlannedChallengeCopiesItsBaseAndOverridesTheValues()
        {
            var c = Curated();
            var p = new VelocityPlanVariant { id = "p1_L3a", level = 2, @base = "L3_B_LongGap", label = "Gaps 67 m", railIndexA = 0, railIndexB = 0,
                startDistanceA = 15, startDistanceB = 185, dangerCentre = 100, dangerHalfWidth = 6, timeLimitSeconds = 90, sceneryLayout = 2 };
            var errors = new List<string>();
            Assert.IsTrue(VelocityPlanValidator.Validate(p, errors), string.Join(", ", errors));
            var baseVariant = c[2][1];
            var v = VelocityPlanLoader.ToVariant(p, baseVariant);
            try
            {
                Assert.AreEqual("p1_L3a", v.variantId);
                Assert.AreEqual(15f, v.startDistanceA); Assert.AreEqual(185f, v.startDistanceB);
                Assert.AreEqual(1, v.directionA); Assert.AreEqual(-1, v.directionB);
                Assert.AreEqual(6f, v.dangerHalfWidth);
                Assert.AreEqual(baseVariant.maximumSpeedOverride, v.maximumSpeedOverride);
                Assert.AreEqual(baseVariant.raceStart, v.raceStart);
                Assert.AreEqual(baseVariant.crossingDistanceA, v.crossingDistanceA);
                Assert.AreNotSame(baseVariant, v);
            }
            finally { VelocityPlanLoader.Release(v); }
        }

        [Test]
        public void UnsafeChallengesAreDroppedAndTooFewFallBack()
        {
            var plan = ReadFixture("velocity_plan_demo_b.json");
            var l3 = plan.levels[2];
            l3.variants[0].startDistanceA = 70;                    // gap of 8 m
            l3.variants[1].initialSpeedA = 20;                     // cannot stop in 48 m
            var l1 = plan.levels[0];
            for (int i = 1; i < l1.variants.Count; i++) l1.variants[i].checkpointCentre = 400;   // only one playable race left
            plan.levels[1].variants[0].@base = "L3_A_Showcase";    // a base of another level
            plan.levels[1].successesRequired = 9;
            var active = VelocityPlanLoader.Sanitize(plan, Curated());
            try
            {
                Assert.IsNull(active.variants[0], "one race is not enough: curated races are used");
                Assert.AreEqual(2, active.variants[2].Count);
                Assert.IsTrue(active.fixes.Exists(x => x.Contains("cannot stop")));
                Assert.IsNull(active.variants[2].Find(v => v.variantId == l3.variants[0].id));
                Assert.AreEqual(3, active.successesRequired[1]);
                Assert.IsTrue(active.fixes.Exists(x => x.Contains("unknown base")));
            }
            finally { Release(active); }
        }

        [Test]
        public void ReasonCodesMatchTheAgent()
        {
            Assert.AreEqual("crossing_conflict", VelocityPlanLoader.ReasonCode(VelocityFailureCause.CrossingConflict));
            Assert.AreEqual("danger_zone", VelocityPlanLoader.ReasonCode(VelocityFailureCause.DangerZone));
            Assert.AreEqual("wrong_answer", VelocityPlanLoader.ReasonCode(VelocityFailureCause.WrongAnswer));
            Assert.AreEqual("rail_end", VelocityPlanLoader.ReasonCode(VelocityFailureCause.RailEnd));
            Assert.AreEqual("", VelocityPlanLoader.ReasonCode(VelocityFailureCause.None));
        }

        [Test]
        public void PlannedVariantsArePlayedInOrderWithoutAnImmediateRepeat()
        {
            var h = new VelocityLevelHistory();
            var order = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                int pick = VelocityAdaptiveVariantManager.PlannedNext(4, h);
                order.Add(pick);
                if (!h.seenVariants.Contains(pick)) h.seenVariants.Add(pick);
                h.recentVariant = pick;
            }
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 0, 1 }, order);
        }

        [Test]
        public void ALevelNeedsItsRequiredSuccesses()
        {
            var p = new VelocitySessionProgress();
            Assert.IsFalse(p.CountSuccess(1, 2));
            Assert.IsTrue(p.CountSuccess(1, 2));
            Assert.IsTrue(p.IsComplete(1));
            p.ResetCompletionFrom(1);
            Assert.AreEqual(0, p.History(1).successes);
            Assert.IsTrue(p.CountSuccess(0, 1));
        }
    }
}