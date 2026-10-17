using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR.Tests
{
    /// <summary>Checks the curated data assets the builder saved (variants, levels, quiz).</summary>
    public sealed class UniformMotionDataTests
    {
        static List<T> All<T>() where T : Object
        {
            var list = new List<T>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/Game_Assets/Uniform_Motion/UniformMotionVR/Data" }))
                list.Add(AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)));
            return list;
        }

        [Test]
        public void EveryCuratedVariantIsValidAndEachLevelHasAtLeastFour()
        {
            var settings = All<UniformMotionGameSettings>();
            Assert.That(settings.Count, Is.EqualTo(1));
            var levels = All<UniformMotionLevelDefinition>();
            Assert.That(levels.Count, Is.EqualTo(3));
            foreach (var level in levels)
            {
                Assert.That(level.variants.Count, Is.GreaterThanOrEqualTo(4), level.name);
                var ids = new HashSet<string>();
                foreach (var v in level.variants)
                {
                    Assert.IsTrue(ids.Add(v.id), "duplicate id " + v.id);
                    Assert.AreEqual(level.id, v.level, v.id);
                    var errors = new List<string>();
                    float z = 9f + v.railDepthOffset;
                    var lane = new UniformLaneGeometry(new Vector3(-0.3f, 1.2f, 0.85f), v.rulerReversed ? new Vector3(6f, 1.2f, z) : new Vector3(-6f, 1.2f, z), v.rulerReversed ? Vector3.left : Vector3.right, 12f);
                    Assert.IsTrue(UniformMotionChallengeValidator.Validate(v, settings[0], lane, errors), string.Join("\n", errors));
                }
            }
        }

        [Test]
        public void VariantsOfALevelDifferInTwoPhysicsValuesAndOneVisibleProperty()
        {
            foreach (var level in All<UniformMotionLevelDefinition>())
                for (int i = 0; i < level.variants.Count; i++)
                    for (int j = i + 1; j < level.variants.Count; j++)
                    {
                        var a = level.variants[i];
                        var b = level.variants[j];
                        int physics = a.IsLevel1
                            ? (a.distance != b.distance ? 1 : 0) + (a.ballSpeed != b.ballSpeed ? 1 : 0)
                            : (a.x0 != b.x0 ? 1 : 0) + (a.velocity != b.velocity ? 1 : 0) + (a.horizon != b.horizon ? 1 : 0);
                        bool visible = a.layoutIndex != b.layoutIndex || a.railDepthOffset != b.railDepthOffset || a.slotYawOffset != b.slotYawOffset || a.rulerReversed != b.rulerReversed;
                        Assert.That(physics, Is.GreaterThanOrEqualTo(2), a.id + " vs " + b.id);
                        Assert.IsTrue(visible, a.id + " vs " + b.id + " must differ visibly");
                    }
        }

        [Test]
        public void ReferenceTrialsMatchThePlan()
        {
            var byId = new Dictionary<string, UniformMotionChallengeVariant>();
            foreach (var v in All<UniformMotionChallengeVariant>()) byId[v.id] = v;
            Assert.That(byId["L1_A"].CorrectTime, Is.EqualTo(2f).Within(1e-5f), "6 m at 3 m/s");
            Assert.That(byId["L2_A"].CorrectPosition, Is.EqualTo(10f).Within(1e-5f), "x0 4, v +2, t 3");
            Assert.That(byId["L2_A"].Displacement, Is.EqualTo(6f).Within(1e-5f));
            Assert.That(byId["L3_A"].CorrectPosition, Is.EqualTo(8f).Within(1e-5f), "x0 2, v +2, T 3");
            Assert.That(byId["L3_C"].CorrectPosition, Is.EqualTo(2f).Within(1e-5f), "x0 8, v -2, T 3");
        }

        [Test]
        public void QuizHasExactlyThePlannedQuestions()
        {
            var qs = All<UniformQuizQuestion>();
            Assert.That(qs.Count, Is.EqualTo(3));
            var correct = new Dictionary<string, string>();
            foreach (var q in qs) correct[q.name] = q.options[q.correctIndex];
            Assert.AreEqual("Covers equal distances in equal times, in one direction", correct["UM_Quiz_Q1_UniformMotion"]);
            Assert.AreEqual("6 m", correct["UM_Quiz_Q2_Displacement"], "2 m/s x 3 s");
            Assert.AreEqual("8 m", correct["UM_Quiz_Q3_FuturePosition"], "2 m + 2 m/s x 3 s");
            foreach (var q in qs) StringAssert.Contains("Hint", q.prompt, q.name + " carries a formula reminder");
        }
    }
}