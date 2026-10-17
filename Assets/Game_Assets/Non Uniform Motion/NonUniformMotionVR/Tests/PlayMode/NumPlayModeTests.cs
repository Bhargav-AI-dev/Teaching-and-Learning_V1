using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TeachingAndLearning.NonUniformMotionVR.Tests
{
    public sealed class NumPlayModeTests
    {
        NumTestPilot pilot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            pilot = new NumTestPilot();
            yield return pilot.Load();
        }

        [TearDown]
        public void TearDown() { Time.timeScale = 1f; }

        [UnityTest]
        public IEnumerator BootsInDesktopModeWithSingletonsAndNoMissingReferences()
        {
            Assert.AreEqual(NumGameState.Introduction, pilot.flow.State);
            Assert.AreEqual(1, pilot.flow.CurrentLevel);
            Assert.AreEqual(NumMeasureMode.Distance, pilot.flow.CurrentMode, "every level starts with sub-level A (distance)");
            Assert.AreSame(pilot.flow.Level.path, pilot.coaster.path, "the cart is on Level 1's own course");
            Assert.IsFalse(pilot.router.XRActive, "no headset: desktop mode");
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude).Length);
            Assert.LessOrEqual(Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include).Length, 1);
            Assert.AreEqual(0, pilot.boot.Validate().Count, string.Join("\n", pilot.boot.Problems));
            Assert.AreEqual(1, Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude).Length);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Level1DistanceGatesKeepEveryDisplayOnTheSameSample()
        {
            Time.timeScale = 6f;
            yield return pilot.StartRide(1); // 10 m gates
            Assert.AreEqual(10f, pilot.flow.CurrentSpacing);
            var probe = new GameObject("RigProbe").AddComponent<NumRigProbe>();
            probe.rig = pilot.follower.rig; probe.seat = pilot.follower.seatAnchor; probe.head = Camera.main.transform;
            var dashboard = Object.FindAnyObjectByType<NumDashboardPresenter>();
            int frames = 0;
            while (pilot.flow.State == NumGameState.Ride)
            {
                yield return null;
                if (pilot.flow.State != NumGameState.Ride) break;
                frames++;
                Assert.AreEqual(pilot.recorder.Current.speed.ToString("0.0") + " m/s", dashboard.ShownSpeed);
                Assert.Less(Vector3.Distance(pilot.coaster.cartRoot.position, pilot.coaster.path.Evaluate(pilot.coaster.VisualDistance).position), 1e-3f);
                Assert.IsFalse(pilot.flow.console.Visible || pilot.flow.popup.Visible || pilot.flow.instruction.IntroVisible, "nothing floats in the centre while riding");
                pilot.router.Dispatch(NumInteractionCommand.TagSlowingDown, "desktop");
                pilot.router.Dispatch(NumInteractionCommand.Answer1, "xr");
            }
            Assert.Greater(frames, 10);
            Assert.Less(probe.maxDistance, 1e-3f, "XR Origin follows the seat anchor every rendered frame");
            Assert.Less(probe.maxHeadLocalDrift, 1e-5f, "the tracked camera's local pose is never written by the ride");
            // inputs never changed the motion: identical to a headless run of the same variant with the same gates
            var run = new NumRideSimulation(pilot.coaster.path, pilot.flow.config.physics, pilot.flow.RideVariant).RunToEnd();
            var live = pilot.recorder.Samples;
            Assert.AreEqual(run.samples.Count, live.Count);
            for (int i = 0; i < live.Count; i++) Assert.AreEqual(run.samples[i].speed, live[i].speed, 1e-5f, "sample " + i);
            float T = live[live.Count - 1].time;
            Assert.That(T, Is.InRange(12f, 18f), "Level 1 is about a 15 s ride");
            // equal-distance gaps with recorded (unequal) times
            var r = pilot.flow.LastSubLevel;
            Assert.AreEqual(NumMeasureMode.Distance, r.mode);
            Assert.Greater(r.rows.Count, 8);
            float tmin = float.MaxValue, tmax = 0f;
            foreach (var row in r.rows)
            {
                Assert.AreEqual(10f, row.DeltaDistance, 1e-3f, "every gap is exactly the chosen distance");
                Assert.Greater(row.DeltaTime, 0f);
                tmin = Mathf.Min(tmin, row.DeltaTime); tmax = Mathf.Max(tmax, row.DeltaTime);
            }
            Assert.Greater(tmax - tmin, 0.3f, "equal distances took clearly unequal times");
            // the gate labels show the same recorded gap times
            var gates = pilot.flow.gates;
            Assert.AreEqual(r.rows.Count + 1, gates.ActiveCount);
            for (int i = 0; i < r.rows.Count; i++) StringAssert.Contains(r.rows[i].DeltaTime.ToString("0.00"), gates.LabelText(i + 1));
            // results board, nothing floating while riding was checked above
            Assert.AreEqual(NumGameState.LevelComplete, pilot.flow.State);
            Assert.AreEqual("NEXT: SUB-LEVEL B", pilot.flow.popup.PrimaryLabel);
            Assert.IsFalse(pilot.coaster.Running);
        }

        [UnityTest]
        public IEnumerator Level1TimeMarkersShowUnequalDistances()
        {
            Time.timeScale = 6f;
            yield return pilot.PlaySubLevel(1);
            Assert.AreEqual(NumMeasureMode.Time, pilot.flow.CurrentMode);
            Assert.AreEqual(1, pilot.flow.CurrentLevel);
            yield return pilot.StartRide(0); // a marker every 1 s
            yield return pilot.RideToResults();
            var r = pilot.flow.LastSubLevel;
            Assert.AreEqual(NumMeasureMode.Time, r.mode);
            Assert.Greater(r.rows.Count, 8);
            float dmin = float.MaxValue, dmax = 0f;
            foreach (var row in r.rows) { Assert.AreEqual(1f, row.DeltaTime, 1e-3f); dmin = Mathf.Min(dmin, row.DeltaDistance); dmax = Mathf.Max(dmax, row.DeltaDistance); }
            Assert.Greater(dmax - dmin, 3f, "equal times covered clearly unequal distances");
            Assert.AreEqual(r.rows.Count + 1, pilot.flow.gates.ActiveCount);
            Assert.AreEqual("NEXT LEVEL", pilot.flow.popup.PrimaryLabel);
        }

        [UnityTest]
        public IEnumerator RideAgainKeepsTheSameSubLevel()
        {
            Time.timeScale = 6f;
            yield return pilot.StartRide(2);
            yield return pilot.RideToResults();
            pilot.flow.popup.PressSecondary();
            yield return pilot.WaitFadeDone();
            Assert.AreEqual(NumGameState.Introduction, pilot.flow.State);
            Assert.AreEqual(1, pilot.flow.CurrentLevel);
            Assert.AreEqual(NumMeasureMode.Distance, pilot.flow.CurrentMode);
        }

        [UnityTest]
        public IEnumerator EachLevelRidesItsOwnCourseWithItsShape()
        {
            Time.timeScale = 8f;
            yield return pilot.PlaySubLevel(1);
            yield return pilot.PlaySubLevel(0);
            Assert.AreEqual(2, pilot.flow.CurrentLevel);
            yield return pilot.StartRide(1);
            yield return pilot.RideToResults();
            var cps = pilot.recorder.CheckpointList;
            float T2 = pilot.recorder.Current.time;
            Assert.That(T2, Is.InRange(15f, 24f), "Level 2 is about a 20 s ride");
            pilot.flow.popup.PressPrimary();
            yield return pilot.PlaySubLevel(0);
            Assert.AreEqual(3, pilot.flow.CurrentLevel);
            yield return pilot.StartRide(0);
            yield return pilot.RideToResults();
            var lc = pilot.flow.Level;
            Assert.Greater(lc.path.Evaluate(pilot.recorder.Checkpoint(NumComplexRideLevelController.Top).sample.distance).position.y, 40f, "Level 3 goes very high");
            Assert.Less(pilot.recorder.Checkpoint(NumComplexRideLevelController.Top).Speed, pilot.recorder.Checkpoint(NumComplexRideLevelController.Bottom).Speed);
            Assert.AreEqual("NEXT: SUB-LEVEL B", pilot.flow.popup.PrimaryLabel, "Level 3-A is followed by 3-B");
            pilot.flow.popup.PressPrimary();
            yield return pilot.PlaySubLevel(2);
            Assert.AreEqual(NumGameState.FinalQuiz, pilot.flow.State, "after 3-B comes the final check");
            _ = cps;
        }

        IEnumerator FinalQuiz(int correctAnswers)
        {
            Time.timeScale = 8f;
            yield return pilot.PlayWholeLesson();
            var questions = pilot.flow.FinalQuestions();
            Assert.AreEqual(3, questions.Count, "exactly three final questions");
            CollectionAssert.AreEqual(new[] { "final_L1", "final_L2", "final_L3" }, questions.ConvertAll(q => q.id));
            StringAssert.Contains("Level 1", questions[0].prompt);
            StringAssert.Contains(" m", questions[0].prompt);
            var quiz = pilot.flow.quiz;
            for (int i = 0; i < 3; i++)
            {
                yield return pilot.WaitUntil(() => quiz.AwaitingAnswer, 5f, "quiz question");
                var q = pilot.flow.Assessment.Current;
                int pick = i < correctAnswers ? q.CorrectIndex : (q.CorrectIndex + 1) % q.choices.Count;
                quiz.Select(pick);
                yield return null;
                quiz.Next();
                yield return null;
            }
            Assert.AreEqual(correctAnswers, pilot.flow.Assessment.Score);
        }

        [UnityTest]
        public IEnumerator FinalQuizThreeOfThreeCompletesSafelyWithoutNextScene()
        {
            yield return FinalQuiz(3);
            Assert.AreEqual(NumRouteDestination.NextTopic, pilot.flow.LastRoute);
            Assert.AreEqual(NumGameState.Transition, pilot.flow.State);
            Assert.IsTrue(pilot.flow.CompletionShown);
        }

        [UnityTest]
        public IEnumerator FinalQuizTwoOfThreeRestartsLevel2()
        {
            yield return FinalQuiz(2);
            Assert.AreEqual(NumRouteDestination.RestartLevel2, pilot.flow.LastRoute);
            pilot.flow.quiz.Next();
            yield return pilot.WaitFadeDone();
            Assert.AreEqual(2, pilot.flow.CurrentLevel);
            Assert.AreEqual(NumGameState.Introduction, pilot.flow.State);
        }

        [UnityTest]
        public IEnumerator FinalQuizOneOfThreeRestartsLevel1()
        {
            yield return FinalQuiz(1);
            Assert.AreEqual(NumRouteDestination.RestartLevel1, pilot.flow.LastRoute);
            pilot.flow.quiz.Next();
            yield return pilot.WaitFadeDone();
            Assert.AreEqual(1, pilot.flow.CurrentLevel);
        }

        [UnityTest]
        public IEnumerator FinalQuizZeroOfThreeRestartsLevel1()
        {
            yield return FinalQuiz(0);
            Assert.AreEqual(NumRouteDestination.RestartLevel1, pilot.flow.LastRoute);
        }

        [UnityTest]
        public IEnumerator UserPauseStopsMotionAndSampling()
        {
            Time.timeScale = 4f;
            yield return pilot.StartRide(1);
            yield return new WaitForSecondsRealtime(0.5f);
            pilot.router.Dispatch(NumInteractionCommand.Pause, "desktop");
            yield return null;
            int n = pilot.recorder.Samples.Count;
            float t = pilot.coaster.SimTime, d = pilot.coaster.Distance;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(n, pilot.recorder.Samples.Count);
            Assert.AreEqual(t, pilot.coaster.SimTime);
            Assert.AreEqual(d, pilot.coaster.Distance);
            pilot.router.Dispatch(NumInteractionCommand.Pause, "xr");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.Greater(pilot.recorder.Samples.Count, n);
        }

        [UnityTest]
        public IEnumerator DesktopAndXRCommandsReachTheSameFlow()
        {
            yield return pilot.WaitFadeDone();
            int before = pilot.flow.CommandCount;
            bool open = pilot.flow.evidenceGraphPanel.activeSelf;
            pilot.router.Dispatch(NumInteractionCommand.ToggleGraph, "desktop");
            Assert.AreEqual(!open, pilot.flow.evidenceGraphPanel.activeSelf);
            pilot.router.Dispatch(NumInteractionCommand.ToggleGraph, "xr");
            Assert.AreEqual(open, pilot.flow.evidenceGraphPanel.activeSelf);
            Assert.AreEqual(before + 2, pilot.flow.CommandCount);
            pilot.router.Dispatch(NumInteractionCommand.StartConfirm, "xr");
            Assert.AreEqual(NumGameState.Prediction, pilot.flow.State, "XR confirm opens the distance choice like Space");
            yield return null;
        }

        [UnityTest]
        public IEnumerator EmergencyStopEasesToZeroAndExitsTheAttempt()
        {
            Time.timeScale = 4f;
            yield return pilot.StartRide(1);
            yield return new WaitForSecondsRealtime(1.0f);
            Assert.Greater(pilot.coaster.Speed, 0.5f);
            pilot.router.Dispatch(NumInteractionCommand.EmergencyStop, "desktop");
            float prev = pilot.coaster.Speed;
            while (pilot.flow.State == NumGameState.Ride)
            {
                yield return null;
                Assert.LessOrEqual(pilot.coaster.Speed, prev + 1e-4f);
                prev = pilot.coaster.Speed;
            }
            Assert.AreEqual(NumGameState.Introduction, pilot.flow.State);
        }
    }
}