using NUnit.Framework;

namespace TeachingAndLearning.AccelerationRetardation.Tests
{
    /// <summary>Level 3 touchdown limits: speed 0 to 2 m/s, offset 1.5 m, tilt 8 degrees (boundaries inclusive).</summary>
    public sealed class ArLandingEvaluatorTests
    {
        static ArMissionResult Land(ArRocketMissionVariant v, double contactSpeed, double offset, double tilt)
        {
            var e = new ArLandingMissionEvaluator();
            e.Begin(v);
            double pad = v.LandingStartDistance;
            e.Evaluate(ArTestData.S(0.0, 0.0, v.startSpeed, 0.0));
            e.Evaluate(ArTestData.S(v.durationSeconds, v.PlannedStageDistance, 5.0, -5.0));
            // two samples straddling the pad plane; contact is interpolated halfway
            e.Evaluate(ArTestData.S(v.durationSeconds + 1.0, pad - 0.5, contactSpeed, 0.0, offset, tilt));
            e.Evaluate(ArTestData.S(v.durationSeconds + 1.1, pad + 0.5, contactSpeed, 0.0, offset, tilt));
            return e.Result;
        }

        [Test]
        public void Touchdown_AtTheLimits_Succeeds()
        {
            using (var data = new ArTestData())
            {
                var v = data.L3.Canonical;
                Assert.IsTrue(Land(v, 2.0, 1.5, 8.0).Success);
                Assert.IsTrue(Land(v, 0.0, 0.0, 0.0).Success);
            }
        }

        [Test]
        public void Touchdown_BeyondEachLimit_FailsWithTheRightOutcome()
        {
            using (var data = new ArTestData())
            {
                var v = data.L3.Canonical;
                Assert.AreEqual(ArMissionOutcome.HardImpact, Land(v, v.maxTouchdownSpeed + 0.2, 0.0, 0.0).Outcome);
                Assert.AreEqual(ArMissionOutcome.OffPad, Land(v, 1.0, v.maxPadOffset + 0.1, 0.0).Outcome);
                Assert.AreEqual(ArMissionOutcome.OffPad, Land(v, 1.0, -v.maxPadOffset - 0.1, 0.0).Outcome, "either side of the pad");
                Assert.AreEqual(ArMissionOutcome.TiltExceeded, Land(v, 1.0, 0.0, v.maxTiltDegrees + 0.5).Outcome);
            }
        }

        [Test]
        public void BrakingStage_MustEndInsideTheSpeedWindow()
        {
            using (var data = new ArTestData())
            {
                var v = data.L3.Canonical;
                var e = new ArLandingMissionEvaluator();
                e.Begin(v);
                e.Evaluate(ArTestData.S(0.0, 0.0, v.startSpeed, 0.0));
                e.Evaluate(ArTestData.S(v.durationSeconds, v.PlannedStageDistance, v.qualificationMax + 3.0, -4.0));
                Assert.IsTrue(e.IsFinished);
                Assert.AreEqual(ArMissionOutcome.BrakedTooLate, e.Result.Outcome);
            }
        }
    }
}