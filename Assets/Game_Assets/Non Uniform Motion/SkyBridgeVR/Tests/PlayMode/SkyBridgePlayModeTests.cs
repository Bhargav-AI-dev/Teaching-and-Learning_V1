using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TeachingAndLearning.NonUniformMotionVR.Tests
{
    /// <summary>
    /// Plays the real scene as a guest (desktop mode in the test runner, sped up with Time.timeScale, which the lesson
    /// itself never changes). The answers are read from the developer data only to drive the test.
    /// </summary>
    public sealed class SkyBridgePlayModeTests
    {
        const string ScenePath = "Assets/Scenes/Non_Unifrom_Motion.unity";
        SkyBridgeGameFlow flow;
        SkyBridgeSceneBindings b;

        [UnitySetUp]
        public IEnumerator Load()
        {
            TeachingAndLearning.StudentData.CurrentStudent.Set(null);   // guest: no picker, nothing recorded
            SkyBridgeBootstrap.TestSeed = 12345;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(ScenePath);
#endif
            yield return null;
            flow = Object.FindAnyObjectByType<SkyBridgeGameFlow>();
            b = flow.bindings;
            yield return Until(() => flow.State == SkyBridgeGameState.Intro, 5f);
            Time.timeScale = 20f;
        }

        [TearDown]
        public void Reset()
        {
            Time.timeScale = 1f;
            SkyBridgeBootstrap.TestSeed = 0;
        }

        static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail("timed out waiting");
                yield return null;
            }
        }

        /// <summary>Picks a choice through the panel (select + BUILD LINK), as a controller would.</summary>
        void Choose(bool correct)
        {
            var pad = b.formula.choices;
            int i = correct ? flow.CorrectChoice : (flow.CorrectChoice + 1) % SkyBridgeChoiceGenerator.Count;
            pad.Select(i);
            pad.Submit();
        }

        /// <summary>Plays the current level to LEVEL COMPLETE with correct choices; crossings start by themselves.</summary>
        IEnumerator PlayLevel()
        {
            Assert.AreEqual(SkyBridgeGameState.LevelBriefing, flow.State);
            flow.OnBriefingStart();
            float end = Time.realtimeSinceStartup + 90f;
            while (flow.State != SkyBridgeGameState.LevelComplete)
            {
                Assert.Less(Time.realtimeSinceStartup, end, "level did not finish");
                if (flow.State == SkyBridgeGameState.RepairInput) Choose(true);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SceneHasOneOfEachCoreObject()
        {
            Assert.AreEqual(1, Object.FindObjectsByType<Camera>().Count(c => c.isActiveAndEnabled));
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>().Length);
            Assert.AreEqual(1, Object.FindObjectsByType<EventSystem>().Length);
            Assert.IsEmpty(b.Validate());
            yield break;
        }

        [UnityTest]
        public IEnumerator Level1CompletesWithExactTotalsAndFrozenClockDuringRepair()
        {
            flow.OnMessagePrimary();
            Assert.AreEqual(SkyBridgeGameState.LevelBriefing, flow.State);
            Assert.AreEqual("L1-A", flow.Director.Variant.variantId, "canonical first for a new learner");
            var pool = b.routeBuilder.pool;
            Assert.AreEqual(2, Enumerable.Range(0, 3).Count(i => pool[i].State == SkyBridgeSpanState.Missing));
            for (int i = 0; i < 3; i++) Assert.AreEqual(pool[i].State == SkyBridgeSpanState.Intact, pool[i].deckCollider.enabled, "collider only on intact spans");

            flow.OnBriefingStart();
            Assert.AreEqual(SkyBridgeGameState.ReadyToCross, flow.State, "the intact span is crossed automatically");
            yield return Until(() => flow.State == SkyBridgeGameState.RepairInput, 10f);
            Assert.AreEqual(5.0, flow.Clock.Time, 1e-9);
            Assert.AreEqual(4.0, flow.RouteX, 1e-6);
            Assert.AreEqual(3, flow.Choices.Length);
            Assert.AreEqual(6.0, flow.Choices[flow.CorrectChoice], 1e-9);
            Assert.AreEqual(-1, b.formula.choices.Selected, "nothing pre-selected");
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(5.0, flow.Clock.Time, 1e-9, "clock frozen while solving");
            Choose(true);
            Assert.AreEqual(SkyBridgeGameState.Building, flow.State);
            Assert.IsFalse(pool[1].deckCollider.enabled, "no collider while assembling");
            yield return Until(() => pool[1].deckCollider.enabled, 10f);
            Assert.AreEqual(6f, pool[1].deck.localScale.z, 1e-5f, "deck length from data");
            yield return Until(() => flow.State == SkyBridgeGameState.RepairInput, 10f);
            Choose(true);
            yield return Until(() => flow.State == SkyBridgeGameState.LevelComplete, 10f);
            Assert.AreEqual(15.0, flow.Clock.Time, 1e-9);
            Assert.AreEqual(20.0, flow.RouteX, 1e-6);
            Assert.AreEqual(20.0, flow.Recorder.TotalDistance, 1e-9);
            Assert.AreEqual(3, flow.Recorder.Count);
            CollectionAssert.AreEqual(new[] { 4.0, 6.0, 10.0 }, flow.Recorder.Samples.Select(s => System.Math.Round(s.Distance, 9)).ToArray());
            Assert.AreEqual(1, flow.CompletedLevelPopups);
            Assert.IsTrue(b.levelComplete.IsVisible);
        }

        [UnityTest]
        public IEnumerator WrongAnswerCollapsesEveryDeckAndRecoveryUsesAnEarnedLife()
        {
            flow.OnMessagePrimary();
            flow.OnBriefingStart();
            yield return Until(() => flow.State == SkyBridgeGameState.RepairInput, 10f);
            Choose(false);
            Assert.AreEqual(SkyBridgeGameState.Collapse, flow.State);
            Assert.AreEqual(1, flow.FailureEvents);
            Assert.IsTrue(b.routeBuilder.pool.spans.All(s => s.deckCollider == null || !s.deckCollider.enabled), "every collider off");
            Assert.AreEqual(6.0, flow.LastFailure.required, 1e-9);
            yield return Until(() => flow.State == SkyBridgeGameState.FailureFeedback, 15f);
            Assert.AreEqual(1, flow.FailureEvents, "one failure only");
            Assert.IsTrue(b.collapse.fragments.fragments.All(f => !f.gameObject.activeSelf), "no debris left");
            Assert.IsTrue(b.routeBuilder.pool.spans.All(s => !s.gameObject.activeSelf || !s.deckCollider.enabled), "no colliders left");
            Assert.AreEqual(b.traversal.recoveryX, flow.RouteX, 1e-6, "safe platform");
            Assert.AreEqual(0.0, flow.Clock.Time, "fall time excluded");
            Assert.IsTrue(b.failure.IsVisible);
            Assert.IsFalse(b.failure.useLife.gameObject.activeSelf, "no earned life yet");

            flow.OnUseLife();
            Assert.AreEqual(SkyBridgeGameState.FailureFeedback, flow.State, "cannot spend an unearned life");
            flow.OnFailureEarnLife();
            Assert.AreEqual(SkyBridgeGameState.RecoveryQuestion, flow.State);
            var q = flow.Recovery.Current;
            flow.OnQuestionSubmit(q.correctIndex);
            flow.OnQuestionSubmit(q.correctIndex);   // duplicate press
            Assert.AreEqual(1, flow.Progress.lives.EarnedCount);
            flow.OnQuestionContinue();
            Assert.AreEqual(SkyBridgeGameState.FailureFeedback, flow.State);
            flow.OnUseLife();
            Assert.AreEqual(SkyBridgeGameState.LevelBriefing, flow.State);
            Assert.AreNotEqual("L1-A", flow.Director.Variant.variantId, "a different variant after a failure");
            Assert.AreEqual(SkyBridgeLifeSlotState.Spent, flow.Progress.lives[0]);
            Assert.AreEqual(SkyBridgeLifeSlotState.Locked, flow.Progress.lives[1], "variant change keeps the session's hearts");
            Assert.AreEqual(0, flow.Recorder.Count);
            Assert.AreEqual(0, flow.Director.RepairedCount);
        }

        [UnityTest]
        public IEnumerator AllLevelsThenTwoOfThreeRepeatsFromLevel2()
        {
            flow.OnMessagePrimary();
            int[] fixes = { 2, 4, 6 };
            double[] times = { 15, 30, 30 };
            for (int level = 0; level < 3; level++)
            {
                yield return PlayLevel();
                Assert.AreEqual(fixes[level], flow.Director.RepairedCount);
                Assert.AreEqual(times[level], flow.Recorder.TotalTime, 1e-9);
                Assert.AreEqual(20.0 * (level + 1), flow.Recorder.TotalDistance, 1e-9);
                flow.OnLevelNext();
            }
            Assert.AreEqual(3, flow.CompletedLevelPopups);
            Assert.AreEqual(SkyBridgeGameState.FinalQuiz, flow.State);
            var quiz = flow.FinalQuiz;
            flow.OnQuizSubmit();
            Assert.AreEqual(SkyBridgeGameState.FinalQuiz, flow.State, "submit needs all three");
            flow.OnQuizOption(0, quiz[0].correctIndex);
            flow.OnQuizOption(1, quiz[1].correctIndex);
            flow.OnQuizOption(2, (quiz[2].correctIndex + 1) % 3);
            flow.OnQuizSubmit();
            Assert.AreEqual(SkyBridgeGameState.QuizResult, flow.State);
            Assert.AreEqual(SkyBridgeRoute.RepeatFromLevel2, flow.LastRoute);
            flow.OnQuizContinue();
            Assert.AreEqual(SkyBridgeGameState.LevelBriefing, flow.State);
            Assert.AreEqual(1, flow.LevelIndex);
            Assert.IsTrue(flow.Progress.completed[0]);
            Assert.IsFalse(flow.Progress.completed[1]);
            Assert.AreNotEqual("L2-A", flow.Director.Variant.variantId, "a different Level 2 bridge");
            Assert.AreEqual(0, flow.Progress.lives.EarnedCount);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ThumbstickAndPrimaryButtonAnswerAGap()
        {
            flow.OnMessagePrimary();
            flow.OnBriefingStart();
            yield return Until(() => flow.State == SkyBridgeGameState.RepairInput, 10f);
            var router = b.input;
            var pad = b.formula.choices;
            router.Dispatch(SkyBridgeCommand.Next);
            Assert.AreEqual(0, pad.Selected, "first flick lands on the top option");
            router.Dispatch(SkyBridgeCommand.Previous);
            Assert.AreEqual(SkyBridgeChoiceGenerator.Count - 1, pad.Selected, "wraps around");
            while (pad.Selected != flow.CorrectChoice) router.Dispatch(SkyBridgeCommand.Next);
            router.Dispatch(SkyBridgeCommand.Confirm);
            Assert.AreEqual(SkyBridgeGameState.Building, flow.State);
            router.Dispatch(SkyBridgeCommand.Next);
            Assert.AreEqual(flow.CorrectChoice, pad.Selected, "no stepping outside the gap");
        }

        [UnityTest]
        public IEnumerator PauseFreezesTheCrossing()
        {
            flow.OnMessagePrimary();
            flow.OnBriefingStart();
            yield return Until(() => flow.State == SkyBridgeGameState.Traversing, 10f);
            yield return null;
            flow.SetPaused(true);
            double t = flow.Clock.Time;
            double x = flow.RouteX;
            for (int i = 0; i < 20; i++) yield return null;
            Assert.AreEqual(t, flow.Clock.Time, 0);
            Assert.AreEqual(x, flow.RouteX, 0);
            Assert.IsTrue(b.pause.IsVisible);
            flow.SetPaused(false);
            yield return Until(() => flow.State == SkyBridgeGameState.RepairInput, 10f);
            Assert.AreEqual(5.0, flow.Clock.Time, 1e-9, "no double counting");
        }
    }
}
