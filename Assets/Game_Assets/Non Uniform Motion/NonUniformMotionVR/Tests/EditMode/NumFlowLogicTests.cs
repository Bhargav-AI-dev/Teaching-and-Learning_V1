using System.Collections.Generic;
using NUnit.Framework;
using TeachingAndLearning.NonUniformMotionVR.EditorTools;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.Tests
{
    public sealed class NumFlowLogicTests
    {
        static readonly string[] Ids = { "A", "B", "C" };

        [Test]
        public void FailedVariantIsNeverImmediatelyRepeated()
        {
            var rng = new System.Random(5);
            for (int i = 0; i < 200; i++)
            {
                var used = new HashSet<string> { "A" };
                Assert.AreNotEqual("A", NumVariantSelector.Pick(Ids, used, "A", rng));
            }
        }

        [Test]
        public void ExhaustionReshufflesButExcludesMostRecent()
        {
            var rng = new System.Random(9);
            var used = new HashSet<string> { "A", "B", "C" };
            string pick = NumVariantSelector.Pick(Ids, used, "C", rng);
            Assert.AreNotEqual("C", pick);
            Assert.AreEqual(0, used.Count, "the used set is cleared after exhaustion");
        }

        [Test]
        public void SeededSelectionIsDeterministic()
        {
            var a = new System.Random(42); var b = new System.Random(42);
            for (int i = 0; i < 20; i++) Assert.AreEqual(NumVariantSelector.Pick(Ids, new HashSet<string>(), "A", a), NumVariantSelector.Pick(Ids, new HashSet<string>(), "A", b));
        }

        [Test]
        public void SelectorWalksUnseenVariantsFirst()
        {
            var level = ScriptableObject.CreateInstance<NumLevelDefinition>();
            foreach (var id in Ids) { var v = ScriptableObject.CreateInstance<NumLevelVariant>(); v.variantId = id; level.variants.Add(v); }
            var go = new GameObject("sel");
            try
            {
                var sel = go.AddComponent<NumVariantSelector>();
                sel.SetSeed(3);
                var progress = new NumSessionProgress();
                var first = sel.SelectFirst(level, progress);
                Assert.AreEqual("A", first.variantId);
                var second = sel.Select(level, progress);
                var third = sel.Select(level, progress);
                Assert.AreNotEqual(first.variantId, second.variantId);
                Assert.AreNotEqual(second.variantId, third.variantId);
                Assert.AreNotEqual(first.variantId, third.variantId, "unseen variants are used before any repeat");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void FinalRoutingForEveryScore()
        {
            Assert.AreEqual(NumRouteDestination.RestartLevel1, NumSceneRouter.Route(0));
            Assert.AreEqual(NumRouteDestination.RestartLevel1, NumSceneRouter.Route(1));
            Assert.AreEqual(NumRouteDestination.RestartLevel2, NumSceneRouter.Route(2));
            Assert.AreEqual(NumRouteDestination.NextTopic, NumSceneRouter.Route(3));
        }

        [Test]
        public void StateMachineTransitions()
        {
            Assert.IsTrue(NumGameStateRules.CanTransition(NumGameState.Boot, NumGameState.Introduction));
            Assert.IsTrue(NumGameStateRules.CanTransition(NumGameState.Introduction, NumGameState.Prediction));
            Assert.IsTrue(NumGameStateRules.CanTransition(NumGameState.Prediction, NumGameState.Ride));
            Assert.IsTrue(NumGameStateRules.CanTransition(NumGameState.Ride, NumGameState.CheckpointPause));
            Assert.IsTrue(NumGameStateRules.CanTransition(NumGameState.CheckpointPause, NumGameState.LevelComplete));
            Assert.IsTrue(NumGameStateRules.CanTransition(NumGameState.LevelFeedback, NumGameState.Introduction));
            Assert.IsTrue(NumGameStateRules.CanTransition(NumGameState.FinalQuiz, NumGameState.Transition));
            Assert.IsFalse(NumGameStateRules.CanTransition(NumGameState.Boot, NumGameState.Ride));
            Assert.IsFalse(NumGameStateRules.CanTransition(NumGameState.Prediction, NumGameState.LevelComplete));
            Assert.IsFalse(NumGameStateRules.CanTransition(NumGameState.Ride, NumGameState.FinalQuiz));
            Assert.IsFalse(NumGameStateRules.CanTransition(NumGameState.LevelComplete, NumGameState.Ride));
        }

        [Test]
        public void FinalAssessmentHasExactlyThreeQuestionsAndScores()
        {
            var config = AssetDatabase.LoadAssetAtPath<NumGameConfig>(NumConfigAssetBuilder.ConfigPath);
            Assume.That(config != null, "build the config first");
            Assert.AreEqual(3, config.finalQuestions.Count);
            var fa = new NumFinalAssessmentController(config.finalQuestions, 1);
            Assert.AreEqual(3, fa.Count);
            for (int i = 0; i < 3; i++) { Assert.IsTrue(fa.Submit(fa.Current.CorrectIndex)); fa.Advance(); }
            Assert.AreEqual(3, fa.Score);
            Assert.AreEqual(NumRouteDestination.NextTopic, fa.Destination);
        }

        [Test]
        public void EveryAuthoredVariantIsValidated()
        {
            var config = AssetDatabase.LoadAssetAtPath<NumGameConfig>(NumConfigAssetBuilder.ConfigPath);
            Assume.That(config != null, "build the config first");
            Assert.IsNull(config.Validate());
            foreach (var l in config.levels)
            {
                Assert.GreaterOrEqual(l.variants.Count, 3);
                foreach (var v in l.variants) Assert.IsTrue(v.validated, v.variantId + ": " + v.validationNote);
            }
        }
    }
}