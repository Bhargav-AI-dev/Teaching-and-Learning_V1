using System.Collections.Generic;
using NUnit.Framework;

namespace TeachingAndLearning.VelocityVR.Tests
{
    public sealed class VelocityFlowLogicTests
    {
        [Test]
        public void AdaptiveSelectionNeverReturnsTheImmediatelyPreviousVariant()
        {
            var diff = new[] { 2, 1, 2, 1 };
            for (int seed = 1; seed < 200; seed++)
            {
                var rng = new System.Random(seed);
                var seen = new List<int>();
                int recent = -1;
                for (int round = 0; round < 12; round++)
                {
                    var reason = round == 0 ? VelocityVariantReason.FirstVisit : (round % 3 == 0 ? VelocityVariantReason.Review : VelocityVariantReason.AfterFailure);
                    int failedDifficulty = reason == VelocityVariantReason.AfterFailure && recent >= 0 ? diff[recent] : -1;
                    int pick = VelocityVariantSelector.Choose(4, diff, seen, recent, reason, failedDifficulty, 0, rng);
                    if (round == 0) Assert.That(pick, Is.EqualTo(0), "first visit uses the showcase variant");
                    else Assert.That(pick, Is.Not.EqualTo(recent), "never repeats the most recent variant");
                    if (!seen.Contains(pick)) seen.Add(pick);
                    recent = pick;
                }
            }
        }

        [Test]
        public void AdaptiveSelectionPrefersUnseenAndEqualOrEasierAfterFailure()
        {
            var diff = new[] { 2, 1, 2, 3 };
            var rng = new System.Random(3);
            int pick = VelocityVariantSelector.Choose(4, diff, new List<int> { 0 }, 0, VelocityVariantReason.AfterFailure, 2, 0, rng);
            Assert.That(pick, Is.EqualTo(2), "unseen, difficulty equal to the failed one (2) beats easier (1) and harder (3)");
            pick = VelocityVariantSelector.Choose(4, diff, new List<int> { 0, 2 }, 2, VelocityVariantReason.AfterFailure, 2, 0, rng);
            Assert.That(pick, Is.EqualTo(1), "next best: unseen and slightly easier");
            pick = VelocityVariantSelector.Choose(4, diff, new List<int> { 0, 1, 2, 3 }, 3, VelocityVariantReason.Review, -1, 0, rng);
            Assert.That(pick, Is.Not.EqualTo(3), "after every variant was seen it reshuffles but still excludes the last one");
            Assert.That(VelocityVariantSelector.Choose(1, new[] { 1 }, new List<int> { 0 }, 0, VelocityVariantReason.AfterFailure, 1, 0, rng), Is.EqualTo(0), "single variant fallback");
        }

        [Test]
        public void AssessmentScoresRouteExactly()
        {
            Assert.That(VelocityAssessmentRouter.RouteForScore(3), Is.EqualTo(VelocityAssessmentRoute.TopicComplete));
            Assert.That(VelocityAssessmentRouter.RouteForScore(2), Is.EqualTo(VelocityAssessmentRoute.ReviewFromLevel2));
            Assert.That(VelocityAssessmentRouter.RouteForScore(1), Is.EqualTo(VelocityAssessmentRoute.RestartFromLevel1));
            Assert.That(VelocityAssessmentRouter.RouteForScore(0), Is.EqualTo(VelocityAssessmentRoute.RestartFromLevel1));
            var correct = new[] { 0, 1, 2 };
            Assert.That(VelocityAssessmentRouter.Score(new[] { 0, 1, 2 }, correct), Is.EqualTo(3));
            Assert.That(VelocityAssessmentRouter.Score(new[] { 0, 0, 2 }, correct), Is.EqualTo(2));
            Assert.That(VelocityAssessmentRouter.Score(new[] { 1, 1, 0 }, correct), Is.EqualTo(1));
            Assert.That(VelocityAssessmentRouter.Score(new[] { 2, 2, 1 }, correct), Is.EqualTo(0));
            Assert.That(VelocityAssessmentRouter.Score(new[] { -1, -1, -1 }, correct), Is.EqualTo(0), "unanswered never counts");
        }

        static VelocitySessionProgress CompletedSession()
        {
            var p = new VelocitySessionProgress();
            for (int i = 0; i < 3; i++) { p.MarkVariantUsed(i, 0); p.MarkComplete(i); }
            p.SetActiveLevel(2);
            p.SetAnswer(0, 0); p.SetAnswer(1, 0); p.SetAnswer(2, 2);
            p.HapticsEnabled = false;
            return p;
        }

        [Test]
        public void ReviewRouteKeepsLevel1AndResetsLevels2And3()
        {
            var p = CompletedSession();
            int start = new VelocityAssessmentRouter().ApplyRoute(VelocityAssessmentRoute.ReviewFromLevel2, p);
            Assert.That(start, Is.EqualTo(1));
            Assert.IsTrue(p.IsComplete(0));
            Assert.IsFalse(p.IsComplete(1));
            Assert.IsFalse(p.IsComplete(2));
            Assert.IsFalse(p.AllAnswered(), "quiz selections are cleared");
            Assert.That(p.History(1).recentVariant, Is.EqualTo(0), "recent variant is remembered so it is not repeated");
            Assert.IsFalse(p.HapticsEnabled, "preferences survive a review route");
        }

        [Test]
        public void RestartRouteResetsEveryLevel()
        {
            var p = CompletedSession();
            int start = new VelocityAssessmentRouter().ApplyRoute(VelocityAssessmentRoute.RestartFromLevel1, p);
            Assert.That(start, Is.EqualTo(0));
            for (int i = 0; i < 3; i++) Assert.IsFalse(p.IsComplete(i));
            Assert.IsFalse(p.AllAnswered());
            var q = CompletedSession();
            Assert.That(new VelocityAssessmentRouter().ApplyRoute(VelocityAssessmentRoute.TopicComplete, q), Is.EqualTo(-1));
            Assert.IsTrue(q.AllLevelsComplete());
        }

        [Test]
        public void LevelBoardShowsLockedCurrentComplete()
        {
            var p = new VelocitySessionProgress();
            p.SetActiveLevel(1);
            p.MarkComplete(0);
            Assert.That(p.BoardState(0, false), Is.EqualTo(VelocityLevelBoardState.Complete));
            Assert.That(p.BoardState(1, false), Is.EqualTo(VelocityLevelBoardState.Current));
            Assert.That(p.BoardState(2, false), Is.EqualTo(VelocityLevelBoardState.Locked));
        }

        [Test]
        public void IllegalStateTransitionsAreRejected()
        {
            var m = new VelocityGameStateMachine();
            Assert.IsFalse(m.TryTransition(VelocityGameState.LevelRunning), "Boot cannot jump to running");
            Assert.IsTrue(m.TryTransition(VelocityGameState.Introduction));
            Assert.IsTrue(m.TryTransition(VelocityGameState.LevelBriefing));
            Assert.IsFalse(m.TryTransition(VelocityGameState.LevelRunning), "must pass through LevelReady");
            Assert.IsTrue(m.TryTransition(VelocityGameState.LevelReady));
            Assert.IsFalse(m.TryTransition(VelocityGameState.LevelComplete), "cannot complete before running");
            Assert.IsTrue(m.TryTransition(VelocityGameState.LevelRunning));
            Assert.IsTrue(m.TryTransition(VelocityGameState.Paused));
            Assert.IsTrue(m.TryResume());
            Assert.That(m.Current, Is.EqualTo(VelocityGameState.LevelRunning));
            Assert.IsTrue(m.TryTransition(VelocityGameState.LevelFailed));
            Assert.IsFalse(m.TryTransition(VelocityGameState.Paused), "no pause over a blocking popup");
            Assert.IsFalse(m.TryTransition(VelocityGameState.LevelBriefing), "a failure must go through a new-variant transition");
            Assert.IsTrue(m.TryTransition(VelocityGameState.FailureReplay));
            Assert.IsTrue(m.TryTransition(VelocityGameState.LevelFailed));
            Assert.IsTrue(m.TryTransition(VelocityGameState.VariantTransition));
            Assert.IsTrue(m.TryTransition(VelocityGameState.LevelBriefing));
            Assert.IsFalse(m.TryTransition(VelocityGameState.FinalQuiz));
            Assert.IsFalse(VelocityGameStateMachine.IsLegal(VelocityGameState.FinalQuiz, VelocityGameState.LevelBriefing));
            Assert.IsTrue(VelocityGameStateMachine.IsLegal(VelocityGameState.QuizResult, VelocityGameState.LevelBriefing));
            Assert.IsTrue(VelocityGameStateMachine.IsLegal(VelocityGameState.LevelComplete, VelocityGameState.FinalQuiz));
            Assert.IsTrue(VelocityGameStateMachine.IsLegal(VelocityGameState.LevelRunning, VelocityGameState.LevelQuestion));
            Assert.IsTrue(VelocityGameStateMachine.IsLegal(VelocityGameState.LevelQuestion, VelocityGameState.LevelComplete));
            Assert.IsTrue(VelocityGameStateMachine.IsLegal(VelocityGameState.LevelQuestion, VelocityGameState.LevelFailed));
            Assert.IsFalse(VelocityGameStateMachine.IsLegal(VelocityGameState.LevelQuestion, VelocityGameState.LevelBriefing), "a question must be answered");
            Assert.IsFalse(VelocityGameStateMachine.IsLegal(VelocityGameState.TopicComplete, VelocityGameState.LevelBriefing));
        }

        [Test]
        public void DeadZoneMapsTheThumbstick()
        {
            Assert.That(VelocityInputRouter.ApplyDeadZone(0.19f, 0.2f), Is.EqualTo(0f));
            Assert.That(VelocityInputRouter.ApplyDeadZone(-0.2f, 0.2f), Is.EqualTo(0f).Within(1e-6f));
            Assert.That(VelocityInputRouter.ApplyDeadZone(1f, 0.2f), Is.EqualTo(1f).Within(1e-6f));
            Assert.That(VelocityInputRouter.ApplyDeadZone(-0.6f, 0.2f), Is.EqualTo(-0.5f).Within(1e-5f));
        }
    }
}