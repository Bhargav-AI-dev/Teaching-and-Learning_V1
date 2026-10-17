using System.Collections.Generic;
using NUnit.Framework;
using TeachingAndLearning.NonUniformMotionVR.EditorTools;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.Tests
{
    public sealed class NumMotionTests
    {
        static NumMotionParameters P(float rolling = 0.1f, float drag = 0.001f)
        {
            return new NumMotionParameters { gravity = 9.81f, rollingResistance = rolling, dragCoefficient = drag, controlledResponse = 1.6f, controlledMaxAcceleration = 15f, safetyMinimumSpeed = 1.2f, timeScale = 1f };
        }

        static NumStepInput Free(float ty) { return new NumStepInput { tangentY = ty, assessed = true, stopRemaining = -1f }; }

        [Test]
        public void ArcLengthIsMonotonicWithCorrectEndpoints()
        {
            float r = 10f;
            var t = new NumArcLengthTable(u => new Vector3(Mathf.Cos(u) * r, 0f, Mathf.Sin(u) * r), Mathf.PI * 2f, 4000);
            Assert.IsTrue(t.IsMonotonic());
            Assert.AreEqual(2f * Mathf.PI * r, t.Length, 0.01f);
            Assert.AreEqual(0f, t.ParameterAtDistance(0f));
            Assert.AreEqual(Mathf.PI * 2f, t.ParameterAtDistance(t.Length), 1e-4f);
        }

        [Test]
        public void DistanceToParameterIsAccurate()
        {
            float r = 10f;
            var t = new NumArcLengthTable(u => new Vector3(Mathf.Cos(u) * r, 0f, Mathf.Sin(u) * r), Mathf.PI * 2f, 4000);
            for (float d = 1f; d < t.Length; d += 7.3f) Assert.AreEqual(d / r, t.ParameterAtDistance(d), 1e-3f);
        }

        [Test]
        public void TrackPathFramesFollowArcLength()
        {
            var go = new GameObject("p");
            try
            {
                var path = go.AddComponent<NumTrackPath>();
                path.knots = NumCourseDesign.Knots();
                path.Rebuild();
                Assert.IsTrue(path.ArcTable.IsMonotonic());
                float step = 0.5f, worst = 0f;
                for (float d = 0f; d < path.Length - step; d += step)
                    worst = Mathf.Max(worst, Mathf.Abs(Vector3.Distance(path.Evaluate(d).position, path.Evaluate(d + step).position) - step));
                Assert.Less(worst, 0.01f, "equal distance steps must be equal steps along the rail");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void UphillTangentGivesNegativeGravityComponent()
        {
            Assert.Less(NumLongitudinalMotionModel.GravityAlongTrack(9.81f, new Vector3(0f, 0.5f, 0.866f)), 0f);
            Assert.AreEqual(-9.81f * 0.5f, NumLongitudinalMotionModel.GravityAlongTrack(9.81f, new Vector3(0f, 0.5f, 0.866f)), 1e-4f);
        }

        [Test]
        public void DownhillTangentGivesPositiveGravityComponent()
        {
            Assert.Greater(NumLongitudinalMotionModel.GravityAlongTrack(9.81f, new Vector3(0f, -0.3f, 0.95f)), 0f);
            var r = NumLongitudinalMotionModel.Step(new NumMotionState { speed = 5f }, Free(-0.3f), P(), 0.02f);
            Assert.Greater(r.state.speed, 5f);
        }

        [Test]
        public void ResistanceOpposesMotionAndNeverReverses()
        {
            var s = new NumMotionState { speed = 3f };
            for (int i = 0; i < 2000; i++) s = NumLongitudinalMotionModel.Step(s, Free(0f), P(0.5f, 0.01f), 0.02f).state;
            Assert.AreEqual(0f, s.speed);
            var up = NumLongitudinalMotionModel.Step(new NumMotionState { speed = 0.1f }, Free(0.6f), P(), 0.02f);
            Assert.GreaterOrEqual(up.state.speed, 0f, "the cart never reverses");
            Assert.Greater(up.resistance, 0f);
        }

        [Test]
        public void FixedStepIsRepeatable()
        {
            var a = new NumMotionState { speed = 8f };
            var b = new NumMotionState { speed = 8f };
            for (int i = 0; i < 500; i++)
            {
                float ty = Mathf.Sin(i * 0.05f) * 0.4f;
                a = NumLongitudinalMotionModel.Step(a, Free(ty), P(), 0.02f).state;
                b = NumLongitudinalMotionModel.Step(b, Free(ty), P(), 0.02f).state;
            }
            Assert.AreEqual(a.speed, b.speed);
            Assert.AreEqual(a.distance, b.distance);
        }

        [Test]
        public void AverageAccelerationAndZeroTimeGuard()
        {
            Assert.IsTrue(NumLongitudinalMotionModel.TryAverageAcceleration(4f, 16f, 4f, out float a));
            Assert.AreEqual(3f, a, 1e-5f);
            Assert.IsFalse(NumLongitudinalMotionModel.TryAverageAcceleration(4f, 16f, 0f, out float z));
            Assert.AreEqual(0f, z);
            Assert.IsNull(NumAnswerEvaluator.AccelerationChoices(4f, 16f, 0f, 4), "no question may be created when elapsed time is zero");
            var choices = NumAnswerEvaluator.AccelerationChoices(4f, 16f, 4f, 4);
            Assert.AreEqual(4, choices.Count);
            Assert.AreEqual("3.00 m/s\u00B2", choices.Find(c => c.correct).text);
            Assert.AreEqual(1, choices.FindAll(c => c.correct).Count);
        }

        static List<NumMotionSample> Samples(System.Func<float, float> speed, System.Func<float, Vector3> tangent, float seconds)
        {
            var l = new List<NumMotionSample>();
            for (float t = 0f; t <= seconds + 1e-4f; t += 0.1f) l.Add(new NumMotionSample { time = t, speed = speed(t), tangent = tangent(t) });
            return l;
        }

        [Test]
        public void SpeedTrendClassification()
        {
            Assert.AreEqual(NumSpeedTrend.Increasing, NumVelocityAnalyzer.Trend(4f, 16f, 0.6f));
            Assert.AreEqual(NumSpeedTrend.Decreasing, NumVelocityAnalyzer.Trend(8f, 2f, 0.6f));
            Assert.AreEqual(NumSpeedTrend.Constant, NumVelocityAnalyzer.Trend(10f, 10.3f, 0.6f));
            var s = Samples(t => 8f - t, t => Vector3.forward, 6f);
            var iv = NumVelocityAnalyzer.Classify(s, 0f, 6f, 0.6f, 6f);
            Assert.AreEqual(NumSpeedTrend.Decreasing, iv.trend);
            Assert.IsFalse(iv.directionChanging);
            Assert.IsTrue(iv.VelocityChanging);
        }

        [Test]
        public void DirectionChangeIsDetectedAtConstantSpeed()
        {
            var s = Samples(t => 10f, t => new Vector3(Mathf.Sin(t * 0.5f), 0f, Mathf.Cos(t * 0.5f)), 5f);
            var iv = NumVelocityAnalyzer.Classify(s, 0f, 5f, 0.6f, 6f);
            Assert.AreEqual(NumSpeedTrend.Constant, iv.trend);
            Assert.IsTrue(iv.directionChanging);
            Assert.IsTrue(iv.VelocityChanging, "velocity changes when only the direction changes");
            var segs = NumVelocityAnalyzer.Segment(s, 0.3f, 6f, 0.8f);
            Assert.AreEqual(1, segs.Count);
            Assert.IsTrue(segs[0].directionChanging);
        }

        [Test]
        public void GraphCoordinateMappingAndBounds()
        {
            var p = NumGraphMeshBuilder.Map(10f, 5f, new Vector2(2f, 1f), 20f, 20f);
            Assert.AreEqual(1f, p.x, 1e-5f);
            Assert.AreEqual(0.25f, p.y, 1e-5f);
            var clamped = NumGraphMeshBuilder.Map(50f, 99f, new Vector2(2f, 1f), 20f, 20f);
            Assert.AreEqual(new Vector2(2f, 1f), clamped);
            Assert.AreEqual(20f, NumGraphMeshBuilder.NiceMax(17.8f + 1f, 5f, 10f));
            Assert.AreEqual(10f, NumGraphMeshBuilder.NiceMax(2f, 5f, 10f));
            var pts = new List<Vector2>();
            for (int i = 0; i < 1000; i++) pts.Add(new Vector2(i, Mathf.Sin(i * 0.01f)));
            var keep = NumGraphMeshBuilder.Downsample(pts, 200, new[] { 333, 777 });
            Assert.LessOrEqual(keep.Count, 260);
            Assert.Contains(333, keep); Assert.Contains(777, keep); Assert.Contains(0, keep); Assert.Contains(999, keep);
        }
    }
}