using System.Collections.Generic;
using NUnit.Framework;

namespace TeachingAndLearning.AccelerationRetardation.Tests
{
    /// <summary>The Level 1 and Level 2 mission data: answers follow from the formulas shown on the card and are multiples of 10 m/s.</summary>
    public sealed class ArFreePlayRulesTests
    {
        [Test]
        public void Level1_EveryMissionAnswer_FollowsFromTwoHOverT_IsAMultipleOfTen_AndIsOnTheDial()
        {
            using (var data = new ArTestData())
            {
                Assert.GreaterOrEqual(data.L1.variants.Count, 4);
                foreach (var v in data.L1.variants)
                {
                    double answer = ArFreePlayRules.L1AnswerVelocity(v.targetHeight, v.durationSeconds);
                    Assert.AreEqual(2.0 * v.targetHeight / v.durationSeconds, answer, 1e-12, v.variantId);
                    Assert.IsTrue(ArFreePlayRules.IsMultipleOf(answer, 10), v.variantId + " answer " + answer);
                    Assert.IsTrue(ArFreePlayRules.IsOnDial(answer, v), v.variantId + " is on the 10..100 dial");
                    Assert.AreEqual(v.targetHeight, ArFreePlayRules.L1HeightReached(answer, v.durationSeconds), 1e-9, "h = (v / 2) x t gives back the target");
                    Assert.AreEqual(10, v.dialMin); Assert.AreEqual(100, v.dialMax); Assert.AreEqual(10, v.dialStep);
                    Assert.Greater(v.massKg, 0.0, "the card shows the mass");
                }
            }
        }

        [Test]
        public void Level1_TheSimulationAgreesWithTheFormula_OnlyTheAnswerSucceeds_TooLowFallsShort_TooHighOvershoots()
        {
            using (var data = new ArTestData())
            {
                foreach (var v in data.L1.variants)
                {
                    double answer = ArFreePlayRules.L1AnswerVelocity(v.targetHeight, v.durationSeconds);
                    for (int pick = 10; pick <= 100; pick += 10)
                    {
                        var r = ArFreePlaySimulator.RunLaunch(v, pick);
                        Assert.IsNotNull(r, v.variantId + " pick " + pick);
                        Assert.AreEqual(ArFreePlayRules.L1HeightReached(pick, v.durationSeconds), r.Distance, 1e-6, "simulated height equals v t / 2");
                        Assert.AreEqual(ArFreePlayRules.ClassifyL1(pick, v), r.Outcome, v.variantId + " pick " + pick);
                        if (pick == (int)answer) Assert.IsTrue(r.Success);
                        else Assert.AreEqual(pick < answer ? ArMissionOutcome.FellShort : ArMissionOutcome.Overshot, r.Outcome);
                    }
                }
            }
        }

        [Test]
        public void Level1_MassDoesNotChangeTheOutcome()
        {
            using (var data = new ArTestData())
            {
                var v = data.L1.variants[0];
                double answer = ArFreePlayRules.L1AnswerVelocity(v.targetHeight, v.durationSeconds);
                double original = v.massKg;
                foreach (double m in new[] { 100.0, original, 90000.0 })
                {
                    v.massKg = m;
                    Assert.IsTrue(ArFreePlaySimulator.RunLaunch(v, answer).Success, "mass " + m);
                    Assert.IsFalse(ArFreePlaySimulator.RunLaunch(v, answer + 10).Success, "mass " + m);
                }
                StringAssert.Contains("Mass does not change the answer", ArFreePlayFeedback.MissionCardBody(v));
            }
        }

        [Test]
        public void Level1_TheCardShowsTheFormulaAndTheMissionNumbers()
        {
            using (var data = new ArTestData())
            {
                foreach (var v in data.L1.variants)
                {
                    string card = ArFreePlayFeedback.MissionCardBody(v);
                    StringAssert.Contains("distance = average speed", card);
                    StringAssert.Contains("v = 2", card);
                    StringAssert.Contains(((int)v.massKg).ToString(), card);
                    StringAssert.Contains(((int)v.targetHeight).ToString() + " m", card);
                    StringAssert.Contains(((int)v.durationSeconds).ToString() + " s", card);
                }
            }
        }

        [Test]
        public void Level2_Answers_AreMultiplesOfTen_AndEveryWrongDialValueCanBeFixedOnTheDial()
        {
            using (var data = new ArTestData())
            {
                foreach (var v in data.L2.variants)
                {
                    double answer = ArFreePlayRules.L2AnswerVelocity(v);
                    Assert.AreEqual((v.targetHeight - v.hoverAltitude) / v.durationSeconds, answer, 1e-12);
                    Assert.IsTrue(ArFreePlayRules.IsMultipleOf(answer, 10), v.variantId);
                    Assert.IsTrue(ArFreePlayRules.IsOnDial(answer, v), v.variantId);
                    Assert.AreEqual(ArFreePlayRules.L2HoverAltitude, v.hoverAltitude, 0.0);
                    for (int pick = v.dialMin; pick <= v.dialMax; pick += v.dialStep)
                    {
                        bool wrong = pick != (int)answer;
                        Assert.AreEqual(wrong, ArFreePlayRules.L2NeedsAlert(pick, v), v.variantId + " pick " + pick);
                        if (!wrong) continue;
                        double recovery = ArFreePlayRules.L2RecoverySpeed(pick, v);
                        Assert.IsTrue(ArFreePlayRules.IsOnDial(recovery, v), v.variantId + " pick " + pick + " recovery " + recovery);
                        Assert.AreEqual(2.0 * answer - pick, recovery, 1e-9, "distance left / time left = 2 v* - v");
                    }
                }
            }
        }

        [Test]
        public void Level2_TheLaunchAutopilotEndsHoveringAt240m_WrongPicksAlertAndMissWithoutAFix_FixedPicksReachTheTarget()
        {
            using (var data = new ArTestData())
            {
                foreach (var v in data.L2.variants)
                {
                    double answer = ArFreePlayRules.L2AnswerVelocity(v);
                    for (int pick = v.dialMin; pick <= v.dialMax; pick += v.dialStep)
                    {
                        bool isAnswer = pick == (int)answer;
                        var fixedRun = ArFreePlaySimulator.RunClimb(v, pick, true);
                        Assert.AreEqual(240.0, fixedRun.HoverAltitude, 1e-6, "launch ends at 240 m");
                        Assert.AreEqual(0.0, fixedRun.LaunchSpeedAtEnd, 1e-6, "and stops (hover)");
                        Assert.AreEqual(!isAnswer, fixedRun.AlertTriggered);
                        Assert.IsTrue(fixedRun.Success, v.variantId + " pick " + pick + " final " + fixedRun.FinalAltitude);
                        Assert.AreEqual(v.targetHeight, fixedRun.FinalAltitude, 1e-6);
                        var broken = ArFreePlaySimulator.RunClimb(v, pick, false);
                        if (!isAnswer) Assert.Greater(System.Math.Abs(broken.FinalAltitude - v.targetHeight), 1.0, "unfixed climb misses");
                    }
                }
            }
        }

        [Test]
        public void Level3_KeepsTheLandingMissions_WithForgivingTouchdownLimits()
        {
            using (var data = new ArTestData())
            {
                Assert.AreEqual(4, data.L3.variants.Count);
                foreach (var v in data.L3.variants)
                {
                    Assert.AreEqual(4.0, v.maxTouchdownSpeed, 0.0);
                    Assert.AreEqual(4.0, v.maxPadOffset, 0.0);
                    Assert.AreEqual(20.0, v.maxTiltDegrees, 0.0);
                    Assert.AreEqual(1.0, v.qualificationMin, 0.0);
                    Assert.AreEqual(15.0, v.qualificationMax, 0.0);
                    var perfect = ArMissionScriptRunner.Run(data.L3, v, ArMissionScriptRunner.PerfectScript(data.L3, v));
                    Assert.IsTrue(perfect.Result.Success, v.variantId + " " + perfect.Result.Outcome);
                    var idle = ArMissionScriptRunner.Run(data.L3, v, s => ArRocketControlCommand.Idle);
                    Assert.IsFalse(idle.Result.Success, v.variantId + " idle fails");
                }
            }
        }

        [Test]
        public void PlainLanguageWords_NameSpeedingUpConstantSpeedAndSlowingDown()
        {
            Assert.AreEqual("speeding up", ArFreePlayRules.TrendWordForAcceleration(4.0));
            Assert.AreEqual("constant speed", ArFreePlayRules.TrendWordForAcceleration(0.0));
            Assert.AreEqual("slowing down", ArFreePlayRules.TrendWordForAcceleration(-5.0));
            Assert.AreEqual("SPEEDING UP", ArFailureFeedbackFormatter.PlainState(3.0));
            Assert.AreEqual("CONSTANT SPEED", ArFailureFeedbackFormatter.PlainState(0.0));
            Assert.AreEqual("SLOWING DOWN", ArFailureFeedbackFormatter.PlainState(-3.0));
        }
    }
}