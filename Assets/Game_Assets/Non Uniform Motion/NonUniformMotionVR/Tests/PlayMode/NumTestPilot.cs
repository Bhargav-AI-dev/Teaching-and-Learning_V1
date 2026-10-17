using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.NonUniformMotionVR.Tests
{
    /// <summary>Loads the lesson scene and drives it through the same public operations the buttons use.</summary>
    public sealed class NumTestPilot
    {
        public const string ScenePath = "Assets/Scenes/Non_Unifrom_Motion.unity";
        public NumGameFlowController flow;
        public NumAppBootstrap boot;
        public NumCoasterController coaster;
        public NumMotionRecorder recorder;
        public NumInputRouter router;
        public NumRideRigFollower follower;

        public IEnumerator Load(int seed = 777)
        {
            NumAppBootstrap.TestSeed = seed;
            NumAppBootstrap.TestResetProgress = true;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(ScenePath);
#endif
            for (int i = 0; i < 300 && (boot == null || !boot.Started); i++)
            {
                boot = Object.FindAnyObjectByType<NumAppBootstrap>();
                yield return null;
            }
            Assert.IsNotNull(boot, "bootstrap missing");
            Assert.IsTrue(boot.Started, "bootstrap did not start");
            flow = boot.flow; coaster = boot.coaster; router = boot.router; recorder = flow.recorder;
            follower = Object.FindAnyObjectByType<NumRideRigFollower>();
        }

        public IEnumerator WaitUntil(System.Func<bool> cond, float timeoutRealSeconds, string what)
        {
            float t0 = Time.realtimeSinceStartup;
            while (!cond())
            {
                if (Time.realtimeSinceStartup - t0 > timeoutRealSeconds) Assert.Fail("timeout waiting for " + what + " (state " + flow.State + ")");
                yield return null;
            }
        }

        public IEnumerator WaitFadeDone() { yield return WaitUntil(() => !flow.Relocating && (flow.comfort == null || flow.comfort.FadeAlpha <= 0f), 10f, "fade"); yield return null; yield return null; }

        /// <summary>Introduction -> choose distance/time option -> ride starts.</summary>
        public IEnumerator StartRide(int choice = 1)
        {
            yield return WaitFadeDone();
            yield return WaitUntil(() => flow.State == NumGameState.Introduction, 10f, "introduction");
            flow.HandleCommand(NumInteractionCommand.StartConfirm);
            yield return WaitUntil(() => flow.console.AwaitingAnswer, 5f, "choice");
            flow.console.Select(choice);
            yield return null;
            flow.HandleCommand(NumInteractionCommand.StartConfirm);
            yield return WaitUntil(() => flow.State == NumGameState.Ride, 5f, "ride");
        }

        public IEnumerator RideToResults(float timeout = 90f)
        {
            yield return WaitUntil(() => flow.popup.Visible, timeout, "results board");
        }

        /// <summary>Plays one sub-level and presses the results board's primary button.</summary>
        public IEnumerator PlaySubLevel(int choice = 1)
        {
            yield return StartRide(choice);
            yield return RideToResults();
            flow.popup.PressPrimary();
            yield return null;
        }

        /// <summary>All six sub-levels (L1-A ... L3-B) up to the final check.</summary>
        public IEnumerator PlayWholeLesson()
        {
            for (int i = 0; i < 6; i++) yield return PlaySubLevel(i % 3);
            yield return WaitUntil(() => flow.State == NumGameState.FinalQuiz, 10f, "final quiz");
        }    }
}