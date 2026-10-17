using System;
using NUnit.Framework;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR.Tests
{
    public sealed class UniformMotionMathTests
    {
        [TestCase(2f, 3f, 6f)]
        [TestCase(0f, 3f, 0f)]
        [TestCase(-2f, 3f, -6f)]
        [TestCase(1.5f, 4f, 6f)]
        public void DisplacementIsVelocityTimesTimeForSignedVelocity(float v, float t, float d)
        {
            Assert.That(UniformMotionMath.Displacement(v, t), Is.EqualTo(d).Within(1e-5f));
        }

        [Test]
        public void FuturePositionAddsDisplacementToTheStart()
        {
            Assert.That(UniformMotionMath.FuturePosition(2f, 2f, 3f), Is.EqualTo(8f).Within(1e-5f), "x0 = 2, v = 2, t = 3");
            Assert.That(UniformMotionMath.FuturePosition(4f, 2f, 3f), Is.EqualTo(10f).Within(1e-5f), "x0 = 4, v = 2, t = 3");
            Assert.That(UniformMotionMath.FuturePosition(8f, -2f, 3f), Is.EqualTo(2f).Within(1e-5f), "negative velocity moves to smaller x");
            Assert.That(UniformMotionMath.FuturePosition(2f, 2f, 3f), Is.Not.EqualTo(UniformMotionMath.Displacement(2f, 3f)), "final position differs from displacement when x0 != 0");
        }

        [Test]
        public void TravelTimeIsDistanceOverSpeed()
        {
            Assert.That(UniformMotionMath.TravelTime(6f, 3f), Is.EqualTo(2f).Within(1e-5f));
            Assert.That(UniformMotionMath.TravelTime(10.5f, 3.5f), Is.EqualTo(3f).Within(1e-5f));
        }

        [Test]
        public void RequiredLevel3BallSpeedIsEightThirds()
        {
            Assert.That(UniformMotionMath.RequiredVelocity(8f, 0f, 3f), Is.EqualTo(8f / 3f).Within(1e-5f));
            Assert.That(UniformMotionMath.RequiredVelocity(8f, 0f, 3f), Is.EqualTo(2.67f).Within(0.005f));
            Assert.IsTrue(UniformMotionMath.TryRequiredVelocity(new Vector3(8f, 0f, 0f), Vector3.zero, 3f, out Vector3 v));
            Assert.That(v.x, Is.EqualTo(8f / 3f).Within(1e-5f));
        }

        [Test]
        public void InvalidTimeAndSpeedAreRejected()
        {
            Assert.IsFalse(UniformMotionMath.TryTravelTime(6f, 0f, out _), "zero speed");
            Assert.IsFalse(UniformMotionMath.TryTravelTime(6f, -3f, out _), "negative speed");
            Assert.IsFalse(UniformMotionMath.TryTravelTime(-1f, 3f, out _), "negative distance");
            Assert.IsFalse(UniformMotionMath.TryRequiredVelocity(Vector3.one, Vector3.zero, 0f, out _), "T = 0");
            Assert.IsFalse(UniformMotionMath.TryRequiredVelocity(Vector3.one, Vector3.zero, -2f, out _), "T < 0");
            Assert.Throws<ArgumentOutOfRangeException>(() => UniformMotionMath.Displacement(2f, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => UniformMotionMath.TravelTime(6f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => UniformMotionMath.RequiredVelocity(8f, 0f, 0f));
            Assert.IsFalse(UniformMotionMath.IsValidHorizon(0f));
        }

        [Test]
        public void EqualTimeSamplesAreEquallySpaced()
        {
            var s = new UniformMotionSegment(new Vector3(-2f, 1.2f, 9f), new Vector3(2f, 0f, 0f), 5f, 3f);
            float first = Vector3.Distance(s.Evaluate(5f), s.Evaluate(6f));
            for (int k = 1; k < 4; k++)
                Assert.That(Vector3.Distance(s.Evaluate(5f + k), s.Evaluate(6f + k)), Is.EqualTo(first).Within(1e-5f));
            Assert.That(first, Is.EqualTo(2f).Within(1e-5f), "spacing = |v| x 1 s");
            Assert.That(s.Evaluate(4f), Is.EqualTo(s.Origin), "rests at the origin before its start time");
            for (int k = 0; k < 4; k++) Assert.That(s.Evaluate(5f + k).y, Is.EqualTo(1.2f).Within(1e-6f), "constant height");
        }

        [Test]
        public void VariableFrameDurationsDoNotChangeAnalyticPosition()
        {
            var a = new GameObject("clockA").AddComponent<UniformSimulationClock>();
            var b = new GameObject("clockB").AddComponent<UniformSimulationClock>();
            try
            {
                a.Configure(1f / 120f, 0.1f);
                b.Configure(1f / 120f, 0.1f);
                for (int i = 0; i < 180; i++) a.Advance(1f / 60f);
                float[] uneven = { 0.004f, 0.031f, 0.017f, 0.09f, 0.002f, 0.05f, 0.023f, 0.011f };
                int k = 0;
                while (b.Time < a.Time - 1e-6f) b.Advance(Mathf.Min(uneven[k++ % uneven.Length], a.Time - b.Time + 1e-4f));
                Assert.That(b.Time, Is.EqualTo(a.Time).Within(1e-5f));
                var seg = new UniformMotionSegment(Vector3.zero, new Vector3(2.5f, 0f, 0f), 0f, 3f);
                Assert.That(Vector3.Distance(seg.Evaluate(a.Time), seg.Evaluate(b.Time)), Is.LessThan(1e-4f));
                Assert.That(seg.Evaluate(a.Time).x, Is.EqualTo(2.5f * a.Time).Within(1e-4f), "no accumulated drift");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(a.gameObject);
                UnityEngine.Object.DestroyImmediate(b.gameObject);
            }
        }

        [Test]
        public void TargetAndBallFromOneClockEventMeetExactlyAtTheHorizon()
        {
            var clock = new UniformManualClock();
            clock.Advance(7.25f);
            float start = clock.Time;
            Vector3 launcher = new Vector3(-0.3f, 1.2f, 0.85f);
            Vector3 targetStart = new Vector3(-4f, 1.2f, 9f);
            Vector3 targetV = new Vector3(2f, 0f, 0f);
            var target = new UniformMotionSegment(targetStart, targetV, start, 3f);
            Vector3 meet = UniformMotionMath.FuturePosition(targetStart, targetV, 3f);
            Assert.IsTrue(UniformMotionMath.TryRequiredVelocity(meet, launcher, 3f, out Vector3 ballV));
            var ball = new UniformMotionSegment(launcher, ballV, start, 3f);
            clock.Advance(3f);
            Assert.That(Vector3.Distance(ball.Evaluate(clock.Time), target.Evaluate(clock.Time)), Is.LessThan(1e-3f));
            Assert.That(Vector3.Distance(ball.Evaluate(start + 2f), target.Evaluate(start + 2f)), Is.GreaterThan(0.5f), "not together earlier");
        }
    }
}