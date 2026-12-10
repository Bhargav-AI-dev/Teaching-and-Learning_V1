using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using TeachingAndLearning.NonUniformMotionVR.EditorTools;

namespace TeachingAndLearning.NonUniformMotionVR.Tests
{
    /// <summary>The saved data assets: 12 valid variants with exact totals and repair counts, canonical answers
    /// recomputed from speed × time, the recovery bank and exactly three final questions.</summary>
    public sealed class SkyBridgeDataTests
    {
        static SkyBridgeLevelDefinition Level(int n) =>
            AssetDatabase.LoadAssetAtPath<SkyBridgeLevelDefinition>(SkyBridgeEditorPaths.Levels + "/SB_Level" + n + ".asset");

        [Test]
        public void AllTwelveVariantsAreValidWithExactTotals()
        {
            int[] fixes = { 2, 4, 6 };
            double[] distance = { 20, 40, 60 };
            double[] time = { 15, 30, 30 };
            int count = 0;
            for (int n = 1; n <= 3; n++)
            {
                var level = Level(n);
                Assert.NotNull(level, "level asset " + n);
                Assert.IsEmpty(SkyBridgeVariantValidator.ValidateLevel(level), "level " + n + " validation");
                Assert.AreEqual(4, level.variants.Length);
                foreach (var v in level.variants)
                {
                    count++;
                    var segs = v.BuildSegments();
                    Assert.AreEqual(fixes[n - 1], segs.Count(s => s.Missing), v.variantId + " missing links");
                    Assert.AreEqual(distance[n - 1], segs.Last().xEnd, 1e-9, v.variantId + " distance");
                    Assert.AreEqual(time[n - 1], segs.Last().tEnd, 1e-9, v.variantId + " time");
                    Assert.IsTrue(segs.All(s => s.speed > 0 && s.speed <= 3.0 + 1e-9), v.variantId + " speeds");
                    Assert.AreEqual(1, segs.Select(s => s.duration).Distinct().Count(), v.variantId + " equal durations");
                    Assert.Greater(segs.Select(s => s.length).Distinct().Count(), 1, v.variantId + " not uniform");
                    for (int i = 1; i < segs.Length; i++) Assert.AreEqual(segs[i - 1].xEnd, segs[i].xStart, 1e-12, "no extra distance between spans");
                }
            }
            Assert.AreEqual(12, count);
        }

        [Test]
        public void CanonicalRequiredLengthsRecomputeFromSpeedTimesTime()
        {
            double[][] expected = { new[] { 6.0, 10.0 }, new[] { 10.0, 5.0, 10.0, 5.0 }, new[] { 5.0, 10.0, 15.0, 10.0, 5.0, 15.0 } };
            for (int n = 1; n <= 3; n++)
            {
                var canonical = Level(n).variants[0];
                Assert.AreEqual("L" + n + "-A", canonical.variantId);
                var answers = canonical.BuildSegments().Where(s => s.Missing).Select(s => SkyBridgeMath.Distance(s.speed, s.duration)).ToArray();
                Assert.AreEqual(expected[n - 1].Length, answers.Length);
                for (int i = 0; i < answers.Length; i++) Assert.AreEqual(expected[n - 1][i], answers[i], 1e-9, "L" + n + " fix " + (i + 1));
            }
            var l1 = Level(1).variants[0].BuildSegments();
            Assert.AreEqual(1.2, l1[1].speed, 1e-12);
            Assert.AreEqual(2.0, l1[2].speed, 1e-12);
        }

        [Test]
        public void QuestionBanksHaveTheRightShape()
        {
            var recovery = AssetDatabase.FindAssets("t:SkyBridgeQuestionDefinition", new[] { SkyBridgeEditorPaths.Questions + "/Recovery" });
            Assert.AreEqual(8, recovery.Length);
            var final = AssetDatabase.FindAssets("t:SkyBridgeQuestionDefinition", new[] { SkyBridgeEditorPaths.Questions + "/Final" });
            Assert.AreEqual(3, final.Length);
            foreach (var guid in recovery.Concat(final))
            {
                var q = AssetDatabase.LoadAssetAtPath<SkyBridgeQuestionDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.AreEqual(3, q.OptionCount, q.questionId);
                Assert.IsNotEmpty(q.feedback, q.questionId);
                Assert.AreEqual(3, new[] { q.correctAnswer, q.distractors[0], q.distractors[1] }.Distinct().Count(), q.questionId + " distinct options");
            }
        }

        [Test]
        public void ValidatorRejectsWrongTotalsAndCounts()
        {
            var level = Level(1);
            var bad = ScriptableObject.CreateInstance<SkyBridgeVariantDefinition>();
            try
            {
                bad.variantId = "BAD"; bad.levelNumber = 1; bad.spanDuration = 5f; bad.distances = new[] { 2f, 3f, 4f }; bad.existingSpans = new[] { 1 };
                Assert.IsTrue(SkyBridgeVariantValidator.Validate(bad, level).Any(e => e.Contains("total distance")));
                bad.distances = new[] { 2f, 3f, 5f }; bad.existingSpans = new int[0];
                Assert.IsTrue(SkyBridgeVariantValidator.Validate(bad, level).Any(e => e.Contains("missing links")));
                bad.distances = new[] { 10f / 3, 10f / 3, 10f / 3 }; bad.existingSpans = new[] { 1 };
                Assert.IsTrue(SkyBridgeVariantValidator.Validate(bad, level).Any(e => e.Contains("uniform")));
                bad.distances = new[] { 2f, -3f, 11f };
                Assert.IsTrue(SkyBridgeVariantValidator.Validate(bad, level).Any(e => e.Contains("positive")));
                bad.distances = new[] { 1f, 1f, 18f }; bad.spanDuration = 5f;
                Assert.IsTrue(SkyBridgeVariantValidator.Validate(bad, level).Any(e => e.Contains("exceeds")));
            }
            finally { Object.DestroyImmediate(bad); }
        }
    }
}
