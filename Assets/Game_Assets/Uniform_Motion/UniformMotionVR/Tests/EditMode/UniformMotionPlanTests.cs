using System.Collections.Generic;
using NUnit.Framework;
using TeachingAndLearning.StudentData;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR.Tests
{
    /// <summary>The agent's plan for Uniform Motion: reading plan.json, making it safe, and the planned order.</summary>
    public sealed class UniformMotionPlanTests
    {
        readonly List<GameObject> made = new List<GameObject>();

        [TearDown]
        public void TearDown() { foreach (var g in made) Object.DestroyImmediate(g); made.Clear(); }

        /// <summary>The scene rail: 12 m, left end at (-6, 1.2, 9), launcher muzzle at (-0.3, 1.2, 0.85).</summary>
        UniformLaneRail Rail()
        {
            var lane = new GameObject("Lane"); made.Add(lane);
            lane.transform.position = new Vector3(0f, 1.2f, 9f);
            var left = new GameObject("Left"); left.transform.SetParent(lane.transform, false); left.transform.localPosition = new Vector3(-6f, 0f, 0f);
            var muzzle = new GameObject("Muzzle"); made.Add(muzzle); muzzle.transform.position = new Vector3(-0.3f, 1.2f, 0.85f);
            var rail = lane.AddComponent<UniformLaneRail>();
            rail.laneRoot = lane.transform;
            rail.leftEnd = left.transform;
            rail.launcherMuzzle = muzzle.transform;
            rail.length = 12f;
            return rail;
        }

        // The shape the agent writes (Agent/tutor_agent/modules/uniform_motion/models.py), trimmed to one challenge per level
        // plus the curated ones it copies.
        const string Json = @"{""schema"": 1, ""module"": ""uniform_motion"", ""planId"": ""s1-20261101T000000"", ""studentId"": ""s1"",
            ""startLevel"": 1, ""questionIds"": [""UM_Quiz_Q1_UniformMotion""], ""generousTolerance"": true, ""unknownField"": 3,
            ""levels"": [
              {""level"": 0, ""successesRequired"": 2, ""maxHints"": 1, ""variants"": [
                 {""id"": ""p1_L1a"", ""level"": 0, ""distance"": 7.5, ""ballSpeed"": 2.5, ""timeOptions"": [3, 18.75, 0.33, 4]},
                 {""id"": ""p1_L1b"", ""level"": 0, ""distance"": 6, ""ballSpeed"": 3, ""timeOptions"": [2, 18, 0.5, 3]},
                 {""id"": ""p1_L1c"", ""level"": 0, ""distance"": 6, ""ballSpeed"": 3, ""timeOptions"": [1, 18, 0.5, 3]}]},
              {""level"": 1, ""successesRequired"": 3, ""maxHints"": 0, ""variants"": [
                 {""id"": ""p1_L2a"", ""level"": 1, ""x0"": 4, ""velocity"": 2, ""observeSeconds"": 2, ""horizon"": 3},
                 {""id"": ""p1_L2b"", ""level"": 1, ""x0"": 8, ""velocity"": -2, ""observeSeconds"": 2, ""horizon"": 3, ""railDepthOffset"": 0.5},
                 {""id"": ""p1_L2c"", ""level"": 1, ""x0"": 11, ""velocity"": 2, ""observeSeconds"": 2, ""horizon"": 3}]},
              {""level"": 2, ""successesRequired"": 2, ""maxHints"": 7, ""variants"": [
                 {""id"": ""p1_L3a"", ""level"": 2, ""x0"": 1, ""velocity"": 3, ""observeSeconds"": 0, ""horizon"": 2, ""rulerReversed"": true},
                 {""id"": ""p1_L3b"", ""level"": 2, ""x0"": 2, ""velocity"": 2, ""observeSeconds"": 0, ""horizon"": 3}]}]}";

        [Test]
        public void ReadsTheAgentPlanAndDropsUnplayableChallenges()
        {
            var raw = JsonUtility.FromJson<UniformMotionPlan>(Json);
            Assert.AreEqual("uniform_motion", raw.module);
            var a = UniformMotionPlanLoader.Sanitize(raw, ScriptableObject.CreateInstance<UniformMotionGameSettings>(), Rail());
            Assert.AreEqual(UniformMotionLevelId.Level2ConstantVelocity, a.startLevel);
            Assert.IsTrue(a.generousTolerance);
            // Level 1: the third challenge has no choice equal to d / v.
            CollectionAssert.AreEqual(new[] { "p1_L1a", "p1_L1b" }, a.variants[0].ConvertAll(v => v.id));
            Assert.AreEqual(2, a.successesRequired[0]);
            Assert.AreEqual(1, a.maxHints[0]);
            // Level 2: 11 + 2 x 3 = 17 m is off the rail; two playable challenges are fewer than the 3 successes needed.
            Assert.IsNull(a.variants[1]);
            Assert.AreEqual(0, a.maxHints[1]);
            // Level 3: both playable; maxHints is clamped.
            Assert.AreEqual(2, a.variants[2].Count);
            Assert.IsTrue(a.variants[2][0].rulerReversed);
            Assert.AreEqual(3, a.maxHints[2]);
            Assert.That(a.fixes, Has.Some.Contains("p1_L1c"));
            Assert.That(a.fixes, Has.Some.Contains("17 m is off the rail"));
        }

        [Test]
        public void GeometryForMatchesConfigure()
        {
            var rail = Rail();
            var planned = rail.GeometryFor(true, 0.5f);
            rail.Configure(true, 0.5f);
            var actual = rail.Geometry;
            Assert.That(Vector3.Distance(planned.RailZero, actual.RailZero), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(planned.RailDirection, actual.RailDirection), Is.LessThan(1e-4f));
            // Same number as the agent (rules.py ball_speed_to): 7 m in 2 s with the rail 0.5 m further back.
            Assert.That(rail.GeometryFor(false, 0.5f).BallSpeedTo(7f, 2f), Is.EqualTo(4.3736f).Within(1e-3f));
        }

        [Test]
        public void PlannedOrderPlaysEachChallengeOnceInOrder()
        {
            var ids = new[] { "a", "b", "c" };
            var seen = new List<string>();
            Assert.AreEqual(0, UniformMotionVariantDeck.FirstUnseen(ids, seen, ""));
            seen.Add("a");
            Assert.AreEqual(1, UniformMotionVariantDeck.FirstUnseen(ids, seen, "a"));
            seen.Add("b"); seen.Add("c");
            Assert.AreEqual(-1, UniformMotionVariantDeck.FirstUnseen(ids, seen, "c"));
        }

        [Test]
        public void FailureCodesMatchTheAgent()
        {
            Assert.AreEqual("wrong_time", UniformMotionPlanLoader.ReasonCode(UniformFailureReason.WrongTime));
            Assert.AreEqual("wrong_marker", UniformMotionPlanLoader.ReasonCode(UniformFailureReason.WrongMarker));
            Assert.AreEqual("temporal_miss", UniformMotionPlanLoader.ReasonCode(UniformFailureReason.TemporalMiss));
            Assert.AreEqual("", UniformMotionPlanLoader.ReasonCode(UniformFailureReason.None));
            Assert.AreEqual("future_position", UniformMotionPlanLoader.QuizConcept(null, 2));
        }
    }
}