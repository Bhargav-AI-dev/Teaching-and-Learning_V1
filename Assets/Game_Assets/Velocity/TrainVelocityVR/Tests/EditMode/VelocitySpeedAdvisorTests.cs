using NUnit.Framework;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR.Tests
{
    public sealed class VelocitySpeedAdvisorTests
    {
        const float Length = 23.8f;

        static VelocityLevelVariant Crossing(float startA, float startB)
        {
            var v = ScriptableObject.CreateInstance<VelocityLevelVariant>();
            v.startDistanceA = startA; v.startDistanceB = startB;
            v.crossingDistanceA = 56f; v.crossingDistanceB = 60f; v.crossingHalfWidth = 4f; v.timeLimitSeconds = 90f;
            return v;
        }

        static VelocityLevelVariant HeadOn(float startA, float startB, float centre, float half)
        {
            var v = ScriptableObject.CreateInstance<VelocityLevelVariant>();
            v.startDistanceA = startA; v.startDistanceB = startB; v.dangerCentre = centre; v.dangerHalfWidth = half; v.timeLimitSeconds = 120f;
            return v;
        }

        [TestCase(13f, 17f)]
        [TestCase(13f, 29f)]
        [TestCase(25f, 13f)]
        public void Level2AdviceNeverPutsBothTrainsInTheCrossing(float startA, float startB)
        {
            var v = Crossing(startA, startB);
            var a = VelocitySpeedAdvisor.Level2(v, Length, 2f, 20f);
            Assert.IsTrue(a.valid);
            Assert.That(a.speedA % 2f, Is.EqualTo(0f), "a speed the + / - buttons can reach");
            Assert.That(a.speedB % 2f, Is.EqualTo(0f));
            // step the trains at their set speed and check the crossing rule every 20 ms
            float lowA = v.crossingDistanceA - v.crossingHalfWidth, highA = v.crossingDistanceA + v.crossingHalfWidth;
            float lowB = v.crossingDistanceB - v.crossingHalfWidth, highB = v.crossingDistanceB + v.crossingHalfWidth;
            bool passedA = false, passedB = false;
            for (float t = 0f; t < v.timeLimitSeconds; t += 0.02f)
            {
                float sA = startA + a.speedA * t, sB = startB + a.speedB * t;
                bool inA = sA + Length * 0.5f >= lowA && sA - Length * 0.5f <= highA;
                bool inB = sB + Length * 0.5f >= lowB && sB - Length * 0.5f <= highB;
                Assert.IsFalse(inA && inB, "both trains in the crossing at t = " + t);
                passedA |= sA - Length * 0.5f > highA;
                passedB |= sB - Length * 0.5f > highB;
            }
            Assert.IsTrue(passedA && passedB, "both trains clear the crossing within the time limit");
        }

        [TestCase(30f, 170f, 100f, 6f)]
        [TestCase(20f, 180f, 100f, 6f)]
        [TestCase(35f, 168f, 105f, 6f)]
        public void Level3AdviceStopsBothTrainsBeforeTheRedZone(float startA, float startB, float centre, float half)
        {
            var v = HeadOn(startA, startB, centre, half);
            var a = VelocitySpeedAdvisor.Level3(v, Length, 2f, 8f, VelocityLevel3HeadOnRescueObjective.MinimumRunMetres);
            Assert.IsTrue(a.valid);
            Assert.That(a.brakeBy - a.brakeFrom, Is.GreaterThanOrEqualTo(4f), "a wide window to press BRAKE");
            Assert.That(a.speedA * a.brakeFrom, Is.GreaterThanOrEqualTo(VelocityLevel3HeadOnRescueObjective.MinimumRunMetres), "both trains have run far enough to count");
            // braking at the last advised moment still stops both fronts outside the red zone
            float stop = a.speedA * a.speedA / (2f * 8f);
            float frontA = startA + Length * 0.5f + a.speedA * a.brakeBy + stop;
            float frontB = startB - Length * 0.5f - a.speedB * a.brakeBy - stop;
            Assert.That(frontA, Is.LessThan(centre - half));
            Assert.That(frontB, Is.GreaterThan(centre + half));
        }

        [Test]
        public void AdviceTextNamesBothSpeedsAndTheBrake()
        {
            string l2 = VelocitySpeedAdvisor.Text(VelocityObjectiveType.DirectionDelivery, Crossing(13f, 17f), Length, 2f, 20f, 8f, 8f);
            StringAssert.Contains("SET THESE VALUES", l2);
            StringAssert.Contains("Train A (east)", l2);
            StringAssert.Contains("Train B (north)", l2);
            string l3 = VelocitySpeedAdvisor.Text(VelocityObjectiveType.HeadOnRescue, HeadOn(30f, 170f, 100f, 6f), Length, 2f, 10f, 8f, 8f);
            StringAssert.Contains("BRAKE", l3);
            Assert.IsEmpty(VelocitySpeedAdvisor.Text(VelocityObjectiveType.CatchUp, Crossing(13f, 17f), Length, 5f, 60f, 8f, 8f), "Level 1 needs no values");
        }
    }
}
