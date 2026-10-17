using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR.Tests
{
    public sealed class UniformMotionRulesTests
    {
        static UniformMotionGameSettings Settings() { return ScriptableObject.CreateInstance<UniformMotionGameSettings>(); }

        static UniformLaneGeometry Lane() { return new UniformLaneGeometry(new Vector3(-0.3f, 1.2f, 0.85f), new Vector3(-6f, 1.2f, 9f), Vector3.right, 12f); }

        static UniformMotionChallengeVariant Rail(UniformMotionLevelId level, float x0, float v, float T, float observe = 2f)
        {
            var a = ScriptableObject.CreateInstance<UniformMotionChallengeVariant>();
            a.id = "T";
            a.level = level;
            a.x0 = x0;
            a.velocity = v;
            a.horizon = T;
            a.observeSeconds = observe;
            return a;
        }

        [Test]
        public void ValidatorRejectsOffRailUnreachableAndInvalidTime()
        {
            var s = Settings();
            var errors = new List<string>();
            Assert.IsTrue(UniformMotionChallengeValidator.Validate(Rail(UniformMotionLevelId.Level3FutureInterception, 2f, 2f, 3f), s, Lane(), errors), string.Join("\n", errors));
            Assert.IsFalse(UniformMotionChallengeValidator.Validate(Rail(UniformMotionLevelId.Level3FutureInterception, 8f, 2f, 3f), s, Lane(), errors), "x = 14 m is off the 12 m rail");
            Assert.IsFalse(UniformMotionChallengeValidator.Validate(Rail(UniformMotionLevelId.Level3FutureInterception, -1f, 2f, 3f), s, Lane(), errors), "x0 off rail");
            Assert.IsFalse(UniformMotionChallengeValidator.Validate(Rail(UniformMotionLevelId.Level3FutureInterception, 2f, 2f, 0f), s, Lane(), errors), "T = 0");
            Assert.IsFalse(UniformMotionChallengeValidator.Validate(Rail(UniformMotionLevelId.Level3FutureInterception, 2f, 3f, 0.5f), s, Lane(), errors), "unreachable ball speed");
            Assert.IsFalse(UniformMotionChallengeValidator.Validate(Rail(UniformMotionLevelId.Level2ConstantVelocity, 4f, 2f, 3f, 3f), s, Lane(), errors), "observation must be shorter than T");
            var l1 = ScriptableObject.CreateInstance<UniformMotionChallengeVariant>();
            l1.id = "L1x"; l1.level = UniformMotionLevelId.Level1StationaryTargets; l1.distance = 6f; l1.ballSpeed = 3f; l1.timeOptions = new[] { 1f, 18f, 3f };
            Assert.IsFalse(UniformMotionChallengeValidator.Validate(l1, s, Lane(), errors), "no option equals d / v");
            l1.ballSpeed = 0f;
            Assert.IsFalse(UniformMotionChallengeValidator.Validate(l1, s, Lane(), errors), "zero speed");
        }

        [Test]
        public void VariantDeckNeverRepeatsThePreviousAndPrefersUnseen()
        {
            var ids = new List<string> { "A", "B", "C", "D" };
            var rng = new System.Random(3);
            var seen = new HashSet<string>();
            string last = "";
            var order = new List<string>();
            for (int i = 0; i < 4; i++)
            {
                int k = UniformMotionVariantDeck.PickIndex(ids, seen, last, rng, out bool reshuffled);
                Assert.IsFalse(reshuffled, "should not reshuffle while unseen variants remain");
                Assert.AreNotEqual(last, ids[k]);
                Assert.IsFalse(seen.Contains(ids[k]), "unseen variants come first");
                seen.Add(ids[k]);
                last = ids[k];
                order.Add(last);
            }
            CollectionAssert.AreEquivalent(ids, order);
            for (int trial = 0; trial < 200; trial++)
            {
                int k = UniformMotionVariantDeck.PickIndex(ids, seen, last, rng, out bool reshuffled);
                Assert.AreNotEqual(last, ids[k], "never the immediately previous variant");
                if (reshuffled) seen.Clear();
                seen.Add(ids[k]);
                last = ids[k];
            }
        }

        [Test]
        public void StateMachineAllowsOnlyLegalTransitions()
        {
            Assert.IsTrue(UniformMotionStateRules.IsLegal(UniformMotionGameState.Boot, UniformMotionGameState.Introduction));
            Assert.IsTrue(UniformMotionStateRules.IsLegal(UniformMotionGameState.Prediction, UniformMotionGameState.ReadyToLaunch));
            Assert.IsTrue(UniformMotionStateRules.IsLegal(UniformMotionGameState.AttemptEvaluating, UniformMotionGameState.Feedback));
            Assert.IsTrue(UniformMotionStateRules.IsLegal(UniformMotionGameState.Feedback, UniformMotionGameState.VariantTransition));
            Assert.IsTrue(UniformMotionStateRules.IsLegal(UniformMotionGameState.LevelComplete, UniformMotionGameState.SuccessReplay));
            Assert.IsTrue(UniformMotionStateRules.IsLegal(UniformMotionGameState.QuizResult, UniformMotionGameState.LevelBriefing));
            Assert.IsTrue(UniformMotionStateRules.IsLegal(UniformMotionGameState.AttemptRunning, UniformMotionGameState.Paused));
            Assert.IsFalse(UniformMotionStateRules.IsLegal(UniformMotionGameState.Prediction, UniformMotionGameState.AttemptRunning), "cannot launch without arming");
            Assert.IsFalse(UniformMotionStateRules.IsLegal(UniformMotionGameState.Feedback, UniformMotionGameState.LevelBriefing), "failure must pass through VariantTransition");
            Assert.IsFalse(UniformMotionStateRules.IsLegal(UniformMotionGameState.AttemptRunning, UniformMotionGameState.Feedback));
            Assert.IsFalse(UniformMotionStateRules.IsLegal(UniformMotionGameState.Introduction, UniformMotionGameState.FinalQuiz));
            Assert.IsFalse(UniformMotionStateRules.IsLegal(UniformMotionGameState.Boot, UniformMotionGameState.Paused));
            Assert.IsFalse(UniformMotionStateRules.IsLegal(UniformMotionGameState.TopicComplete, UniformMotionGameState.LevelBriefing));
        }

        [Test]
        public void QuizRoutesScoresExactly()
        {
            Assert.AreEqual(UniformAssessmentRoute.TopicComplete, UniformMotionAssessmentRouter.Route(3));
            Assert.AreEqual(UniformAssessmentRoute.ReviewFromLevel2, UniformMotionAssessmentRouter.Route(2));
            Assert.AreEqual(UniformAssessmentRoute.ReviewFromLevel1, UniformMotionAssessmentRouter.Route(1));
            Assert.AreEqual(UniformAssessmentRoute.ReviewFromLevel1, UniformMotionAssessmentRouter.Route(0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => UniformMotionAssessmentRouter.Route(4));

            var p = new UniformMotionSessionProgress();
            for (int i = 0; i < 3; i++) { p.levelComplete[i] = true; p.successes[i] = 3; }
            p.quizAnswers[0] = 1;
            Assert.AreEqual(UniformMotionLevelId.Level2ConstantVelocity, UniformMotionAssessmentRouter.Apply(UniformAssessmentRoute.ReviewFromLevel2, p));
            Assert.IsTrue(p.levelComplete[0], "2 correct keeps Level 1");
            Assert.IsFalse(p.levelComplete[1]);
            Assert.IsFalse(p.levelComplete[2]);
            Assert.AreEqual(-1, p.quizAnswers[0], "answers cleared on remediation");
            for (int i = 0; i < 3; i++) p.levelComplete[i] = true;
            Assert.AreEqual(UniformMotionLevelId.Level1StationaryTargets, UniformMotionAssessmentRouter.Apply(UniformAssessmentRoute.ReviewFromLevel1, p));
            Assert.IsFalse(p.levelComplete[0] || p.levelComplete[1] || p.levelComplete[2], "0/1 correct resets all levels");
        }

        [Test]
        public void EvaluatorScoresPredictionAndInterceptionSeparatelyAtTheBoundaries()
        {
            var ok = UniformMotionAttemptEvaluator.EvaluateInterception(UniformMotionLevelId.Level3FutureInterception, "x", 8.25f, 8f, true, 3f, 3f, 0.25f, 0.25f, 0.15f);
            Assert.IsTrue(ok.Success, "error exactly at the 0.25 m tolerance passes");
            var off = UniformMotionAttemptEvaluator.EvaluateInterception(UniformMotionLevelId.Level3FutureInterception, "x", 8.3f, 8f, true, 3f, 3f, 0.3f, 0.25f, 0.15f);
            Assert.AreEqual(UniformFailureReason.WrongMarker, off.Reason, "a lucky hit with a wrong marker does not pass");
            var miss = UniformMotionAttemptEvaluator.EvaluateInterception(UniformMotionLevelId.Level2ConstantVelocity, "x", 10f, 10f, false, 0f, 3f, 0f, 0.25f, 0.15f);
            Assert.AreEqual(UniformFailureReason.MissedHit, miss.Reason);
            var late = UniformMotionAttemptEvaluator.EvaluateInterception(UniformMotionLevelId.Level2ConstantVelocity, "x", 10f, 10f, true, 3.16f, 3f, 0f, 0.25f, 0.15f);
            Assert.AreEqual(UniformFailureReason.TemporalMiss, late.Reason, "0.16 s late is outside 0.15 s");
            var onTime = UniformMotionAttemptEvaluator.EvaluateInterception(UniformMotionLevelId.Level2ConstantVelocity, "x", 10f, 10f, true, 3.14f, 3f, 0f, 0.25f, 0.15f);
            Assert.IsTrue(onTime.Success, "inside the 0.15 s tolerance");

            var lucky = UniformMotionAttemptEvaluator.EvaluateTravelTime("L1", 3f, 2f, true, false, 2f, 0.15f);
            Assert.AreEqual(UniformFailureReason.WrongTime, lucky.Reason, "Level 1: a hit with the wrong time fails");
            var wrongTarget = UniformMotionAttemptEvaluator.EvaluateTravelTime("L1", 2f, 2f, false, true, 1.5f, 0.15f);
            Assert.AreEqual(UniformFailureReason.WrongTarget, wrongTarget.Reason);
            var good = UniformMotionAttemptEvaluator.EvaluateTravelTime("L1", 2f, 2f, true, false, 1.99f, 0.15f);
            Assert.IsTrue(good.Success);
        }
    }
}