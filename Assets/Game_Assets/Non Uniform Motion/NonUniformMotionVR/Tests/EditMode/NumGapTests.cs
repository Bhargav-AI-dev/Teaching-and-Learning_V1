using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.Tests
{
    public sealed class NumGapTests
    {
        static NumMotionSample S(float t, float d, float v, string sec = "drop") { return new NumMotionSample { time = t, distance = d, speed = v, sectionId = sec, tangent = Vector3.forward }; }

        [Test]
        public void GateDistancesAreEquallySpacedInsideTheWindow()
        {
            var g = NumGapAnalysis.GateDistances(28f, 100f, 10f);
            Assert.AreEqual(8, g.Count);
            Assert.AreEqual(28f, g[0]);
            for (int i = 1; i < g.Count; i++) Assert.AreEqual(10f, g[i] - g[i - 1], 1e-4f);
            Assert.LessOrEqual(g[g.Count - 1], 100f);
        }

        [Test]
        public void DistanceRowsUseTheRecordedGateTimes()
        {
            var cps = new List<NumCheckpointResult>
            {
                new NumCheckpointResult { checkpointId = "gate_0", captured = true, sample = S(1f, 10f, 5f) },
                new NumCheckpointResult { checkpointId = "l1_top", captured = true, sample = S(1.5f, 13f, 4f) },
                new NumCheckpointResult { checkpointId = "gate_1", captured = true, sample = S(3f, 20f, 4f) },
                new NumCheckpointResult { checkpointId = "gate_2", captured = true, sample = S(3.5f, 30f, 16f) }
            };
            var rows = NumGapAnalysis.DistanceRows(cps);
            Assert.AreEqual(2, rows.Count, "non-gate checkpoints are ignored");
            Assert.AreEqual(10f, rows[0].DeltaDistance); Assert.AreEqual(2f, rows[0].DeltaTime);
            Assert.AreEqual(10f, rows[1].DeltaDistance); Assert.AreEqual(0.5f, rows[1].DeltaTime);
            Assert.AreEqual(20f, rows[1].AverageSpeed, 1e-4f);
        }

        [Test]
        public void TimeRowsMarkEveryIntervalInsideTheWindow()
        {
            var s = new List<NumMotionSample>();
            for (int i = 0; i <= 60; i++) { float t = i * 0.1f; s.Add(S(t, t * t, 2f * t)); }
            var rows = NumGapAnalysis.TimeRows(s, 1f, 1f, 30f);
            Assert.AreEqual(4, rows.Count);
            foreach (var r in rows) Assert.AreEqual(1f, r.DeltaTime, 1e-4f);
            Assert.Greater(rows[3].DeltaDistance, rows[0].DeltaDistance, "speeding up: later seconds cover more distance");
        }

        static NumSubLevelResult Result(int level, NumMeasureMode mode, float spacing, params (float dd, float dt, string sec)[] rows)
        {
            var r = new NumSubLevelResult { level = level, mode = mode, spacing = spacing };
            float d = 0f, t = 0f;
            int i = 1;
            foreach (var x in rows) { r.rows.Add(new NumGapRow { index = i++, startDistance = d, endDistance = d + x.dd, startTime = t, endTime = t + x.dt, sectionId = x.sec }); d += x.dd; t += x.dt; }
            return r;
        }

        [Test]
        public void FinalQuestionsAreBuiltFromTheLearnersReadings()
        {
            var results = new List<NumSubLevelResult>
            {
                Result(1, NumMeasureMode.Distance, 10f, (10f, 0.7f, "bridge"), (10f, 1.9f, "rise"), (10f, 0.6f, "drop")),
                Result(2, NumMeasureMode.Time, 1f, (6f, 1f, "climb"), (17f, 1f, "descent"), (10f, 1f, "curve")),
                Result(3, NumMeasureMode.Time, 2f, (40f, 2f, "plunge"), (30f, 2f, "steady"), (30.4f, 2f, "steady"))
            };
            var q = NumFinalQuestionBuilder.Build(results, null, id => id);
            Assert.AreEqual(3, q.Count);
            StringAssert.Contains("0.60 s", q[0].prompt);
            StringAssert.Contains("1.90 s", q[0].prompt);
            Assert.AreEqual("Non-uniform: equal distances took unequal times", q[0].choices[q[0].CorrectIndex].text);
            Assert.AreEqual("On the big drop", q[1].choices[q[1].CorrectIndex].text, "the longest 1 s gap was on the drop");
            StringAssert.Contains("30.2 m", q[2].prompt);
            Assert.AreEqual("Uniform: equal distances in equal times", q[2].choices[q[2].CorrectIndex].text);
            foreach (var x in q) Assert.IsNull(x.Validate());
        }

        [Test]
        public void MissingLevelDataFallsBackToAuthoredQuestions()
        {
            var fallback = new List<NumQuestionDefinition>
            {
                new NumQuestionDefinition("f1", "a", "", new NumAnswerChoice("x", true), new NumAnswerChoice("y", false)),
                new NumQuestionDefinition("f2", "b", "", new NumAnswerChoice("x", true), new NumAnswerChoice("y", false)),
                new NumQuestionDefinition("f3", "c", "", new NumAnswerChoice("x", true), new NumAnswerChoice("y", false))
            };
            var q = NumFinalQuestionBuilder.Build(new List<NumSubLevelResult>(), fallback, id => id);
            CollectionAssert.AreEqual(new[] { "f1", "f2", "f3" }, q.ConvertAll(x => x.id));
        }
    }
}