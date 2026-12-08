using System;
using System.Collections;
using NUnit.Framework;
using TeachingAndLearning.StudentData;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TeachingAndLearning.VelocityVR.Tests
{
    public sealed class VelocityPlayModeTests
    {
        VelocitySceneBindings b;
        VelocityKeyboardDriver keyboard;
        VelocityScriptedInput scripted;
        VelocityTestAutopilot pilot;

        [UnitySetUp]
        public IEnumerator Load()
        {
            Time.timeScale = 1f;
            CurrentStudent.Set(null);   // a guest: no picker, nothing recorded
            SceneManager.LoadScene("Velocity");
            yield return null;
            yield return null;
            b = Object.FindAnyObjectByType<VelocitySceneBindings>();
            Assert.IsNotNull(b, "VelocitySceneBindings missing in Velocity.unity");
            pilot = new VelocityTestAutopilot(b);
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Time.timeScale = 1f;
            if (b != null && b.inputRouter != null) b.inputRouter.SetOverride(null);
            keyboard?.Dispose();
            keyboard = null;
            CurrentStudent.Clear();
            if (changedSettings)
            {
                var s = UnityEngine.InputSystem.InputSystem.settings;
                s.backgroundBehavior = savedBackground;
#if UNITY_EDITOR
                s.editorInputBehaviorInPlayMode = savedEditorBehaviour;
#endif
                changedSettings = false;
            }
            yield return null;
        }

        void UseScripted() { scripted = new VelocityScriptedInput(); b.inputRouter.SetOverride(scripted); }
        UnityEngine.InputSystem.InputSettings.BackgroundBehavior savedBackground;
#if UNITY_EDITOR
        UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode savedEditorBehaviour;
#endif
        bool changedSettings;

        void UseKeyboard()
        {
            var s = UnityEngine.InputSystem.InputSystem.settings;
            savedBackground = s.backgroundBehavior;
            s.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            savedEditorBehaviour = s.editorInputBehaviorInPlayMode;
            s.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            changedSettings = true;
            keyboard = new VelocityKeyboardDriver();
        }

        void Feed(VelocityCommand c)
        {
            if (scripted != null) scripted.Set(c);
            if (keyboard != null) keyboard.Apply(c);
        }

        IEnumerator Pilot(Func<bool> until, float realSeconds, string what)
        {
            float end = Time.realtimeSinceStartup + realSeconds;
            while (!until())
            {
                if (Time.realtimeSinceStartup > end)
                    Assert.Fail("Timed out waiting for " + what + " (state " + b.flow.State + ", level " + b.flow.ActiveLevel + ", last action '" + pilot.lastAction + "', failure '" + b.flow.LastFailure.Message + "')");
                Feed(pilot.Next());
                yield return null;
            }
            Feed(new VelocityCommand());
        }

        IEnumerator Press(VelocityCommand c)
        {
            Feed(c);
            yield return null;
            yield return Idle(4);
        }

        IEnumerator Idle(int frames, VelocityCommand c = default)
        {
            for (int i = 0; i < frames; i++) { Feed(c); yield return null; }
        }

        IEnumerator WaitSim(float simSeconds, VelocityCommand c = default)
        {
            float end = Time.time + simSeconds;
            while (Time.time < end) { Feed(c); yield return null; }
        }

        [UnityTest]
        public IEnumerator SceneLoadsWithoutMissingScriptsAndHasOneTrainA_OneTrainB()
        {
            yield return null;
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
                foreach (var c in go.GetComponents<Component>()) Assert.IsNotNull(c, "missing script on " + go.name);
            var trains = Object.FindObjectsByType<VelocityTrainController>(FindObjectsInactive.Include);
            Assert.That(trains.Length, Is.EqualTo(2));
            Assert.That(trains[0].Id, Is.Not.EqualTo(trains[1].Id));
            Assert.IsTrue(b.registry.IsValid);
            Assert.That(b.flow.State, Is.EqualTo(VelocityGameState.Introduction));
            Assert.That(Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include).Length, Is.EqualTo(1));
            VelocityFrameCapture.Save(b.headCamera, "00_introduction");
        }

        [UnityTest]
        public IEnumerator TrainsRunIndependentlyCardsMatchAndMonitorFollowsWithoutMovingTheHead()
        {
            UseScripted();
            Time.timeScale = 3f;
            yield return Pilot(() => b.flow.State == VelocityGameState.LevelRunning, 60f, "level 1 running");
            Vector3 originBefore = b.xrOrigin.position;
            Vector3 headBefore = b.headCamera.transform.position;
            yield return WaitSim(3f);
            var a = b.trainA;
            float targetA = a.TargetSpeed, before = a.RailDistance;
            var followCam = b.followRig.CameraTransform;
            b.registry.Select(VelocityTrainId.A);
            yield return WaitSim(0.5f);
            Vector3 camA = followCam.position;
            yield return Press(new VelocityCommand { selectB = true });
            yield return WaitSim(1f, new VelocityCommand { throttle = 1f });
            Assert.That(b.registry.SelectedId, Is.EqualTo(VelocityTrainId.B));
            Assert.That(a.TargetSpeed, Is.EqualTo(targetA).Within(1e-4f), "selecting B must not change A's target");
            Assert.That(a.RailDistance, Is.GreaterThan(before + 1f), "A keeps moving while B is selected");
            var cardA = Object.FindObjectsByType<VelocityVectorVisualizer>(FindObjectsInactive.Include);
            foreach (var card in cardA)
            {
                var t = card.Train;
                Assert.That(Vector3.Dot(card.ArrowDirection, t.Rail.PositiveDirection * t.DirectionSign), Is.GreaterThan(0.999f), "arrow points along the motion");
                Assert.That(card.DisplayedSignedVelocity, Is.EqualTo(t.SignedVelocity).Within(0.15f), "signed label matches");
                Assert.That(Mathf.Sign(card.DisplayedSignedVelocity), Is.EqualTo(Mathf.Sign(t.SignedVelocity)));
            }
            Assert.That(Vector3.Distance(followCam.position, camA), Is.GreaterThan(0.5f), "monitor camera moved to Train B");
            Assert.That(Vector3.Distance(b.xrOrigin.position, originBefore), Is.LessThan(1e-5f), "XR Origin never moves");
            Assert.That(Vector3.Distance(b.headCamera.transform.position, headBefore), Is.LessThan(1e-4f), "gameplay and the monitor never move the head camera");
            Assert.That(b.cameraFeed.FollowCamera.targetTexture, Is.EqualTo(b.cameraFeed.FeedTexture));
            VelocityFrameCapture.Save(b.headCamera, "01_level1_running");
        }

        [UnityTest]
        public IEnumerator FailureLocksInputThenLoadsADifferentVariantOfTheSameLevel()
        {
            UseScripted();
            Time.timeScale = 3f;
            yield return Pilot(() => b.flow.State == VelocityGameState.LevelReady, 30f, "level 1 ready");
            int firstVariant = b.levelManager.ActiveVariantIndex;
            Assert.That(b.trainA.TargetSpeed, Is.EqualTo(0f).Within(1e-3f), "no preset speed: the learner sets it");
            Assert.That(b.trainB.TargetSpeed, Is.EqualTo(0f).Within(1e-3f), "no preset speed: the learner sets it");
            Assert.IsFalse(b.flow.RequestStart(), "START refused while both speeds are zero");
            Assert.That(b.flow.State, Is.EqualTo(VelocityGameState.LevelReady));
            Assert.That(Mathf.Abs(b.trainA.RailDistance - b.trainB.RailDistance), Is.LessThan(1e-3f), "both start at the same point");
            pilot.wrongLevelAnswer = true;
            pilot.confirmFailures = false;
            yield return Pilot(() => b.flow.State == VelocityGameState.LevelQuestion, 60f, "race finished, question shown");
            Assert.IsTrue(b.levelQuestion.Visible);
            Assert.That(b.tableControls.Length, Is.GreaterThan(0));
            foreach (var go in b.tableControls) Assert.IsFalse(go.activeSelf, go.name + " hides so it cannot cover the question");
            Assert.IsTrue(GameObject.Find("OperatorTable") != null, "the tower floor and desk stay");
            Assert.That(((VelocityLevel1CatchUpObjective)b.levelManager.ActiveObjective).FasterTrain, Is.EqualTo(VelocityTrainId.B), "the 40 m/s train finishes first");
            VelocityFrameCapture.Save(b.headCamera, "14_level1_question");
            yield return Pilot(() => b.flow.State == VelocityGameState.LevelFailed, 20f, "wrong answer");
            Assert.That(b.flow.LastFailure.Cause, Is.EqualTo(VelocityFailureCause.WrongAnswer));
            VelocityFrameCapture.Save(b.headCamera, "15_level1_wrong_answer");            Assert.IsTrue(b.failurePopup.Visible);
            VelocityFrameCapture.Save(b.headCamera, "02_failure_popup");
            float targetBefore = b.trainA.TargetSpeed;
            float posBefore = b.trainA.RailDistance;
            yield return WaitSim(0.6f, new VelocityCommand { throttle = 1f });
            Assert.That(b.trainA.TargetSpeed, Is.EqualTo(targetBefore), "throttle is locked under the popup");
            Assert.That(b.trainA.RailDistance, Is.EqualTo(posBefore).Within(1e-4f), "trains stay frozen");
            Assert.IsFalse(b.flow.RequestSelect(VelocityTrainId.B), "selection is locked under the popup");
            Assert.IsFalse(b.flow.RequestStart());
            Assert.IsTrue(b.flow.RequestWatchReplay());
            Assert.That(b.flow.State, Is.EqualTo(VelocityGameState.FailureReplay));
            yield return WaitSim(1f);
            VelocityFrameCapture.Save(b.headCamera, "03_failure_replay");
            b.flow.RequestSkipReplay();
            yield return null;
            Assert.That(b.flow.State, Is.EqualTo(VelocityGameState.LevelFailed));
            yield return Press(new VelocityCommand { confirm = true });
            float limit = Time.realtimeSinceStartup + 20f;
            while (b.flow.State != VelocityGameState.LevelBriefing && Time.realtimeSinceStartup < limit) { Feed(new VelocityCommand()); yield return null; }
            Assert.That(b.flow.State, Is.EqualTo(VelocityGameState.LevelBriefing));
            Assert.That(b.levelManager.ActiveLevelIndex, Is.EqualTo(0), "same concept");
            Assert.That(b.levelManager.ActiveVariantIndex, Is.Not.EqualTo(firstVariant), "a different variant");
            Assert.That(b.flow.BriefingReason, Is.EqualTo(VelocityVariantReason.AfterFailure));
        }

        [UnityTest]
        public IEnumerator FullCriticalFlowWithDesktopKeyboardIncludingReviewRoute()
        {
            UseKeyboard();
            Time.timeScale = 4f;
            yield return Pilot(() => b.flow.State == VelocityGameState.LevelReady && b.flow.ActiveLevel == 0, 60f, "L1 ready");
            yield return Idle(20);
            StringAssert.Contains("NEXT:", b.objectivePanel.NextStepText, "the NEXT STEP panel guides the player from the first moment");
            VelocityFrameCapture.Save(b.headCamera, "11_level1_ready_next_step");
            yield return Pilot(() => b.flow.State == VelocityGameState.LevelRunning && b.flow.ActiveLevel == 0, 60f, "L1 running");
            yield return WaitSim(2f, default);
            yield return Pilot(() => b.flow.State == VelocityGameState.LevelComplete, 120f, "L1 complete");
            var l1 = (VelocityLevel1CatchUpObjective)b.levelManager.Root(0).Objective;
            Assert.IsTrue(l1.FinishTimeA > 0f && l1.FinishTimeB > 0f, "both finish times recorded");
            Assert.IsTrue(b.completePopup.Visible);
            VelocityFrameCapture.Save(b.headCamera, "04_level1_complete");

            yield return Pilot(() => b.flow.State == VelocityGameState.LevelRunning && b.flow.ActiveLevel == 1, 60f, "L2 running");
            yield return WaitSim(4f, default);
            VelocityFrameCapture.Save(b.headCamera, "05_level2_running");
            yield return Pilot(() => b.flow.State == VelocityGameState.LevelComplete, 240f, "L2 complete");
            var l2 = (VelocityLevel2DirectionDeliveryObjective)b.levelManager.Root(1).Objective;
            Assert.IsTrue(l2.PassTimeA > 0f && l2.PassTimeB > 0f, "both trains passed the crossing without a collision");
            int firstL2Variant = b.levelManager.ActiveVariantIndex;

            yield return Pilot(() => b.flow.State == VelocityGameState.LevelRunning && b.flow.ActiveLevel == 2, 60f, "L3 running");
            Assert.That(b.trainA.DirectionSign, Is.Not.EqualTo(b.trainB.DirectionSign), "Level 3: the trains travel in opposite directions");
            Assert.That(b.trainA.CurrentSpeed, Is.GreaterThan(1f), "both leave at their set speed");
            VelocityFrameCapture.Save(b.headCamera, "06_level3_running");
            yield return Pilot(() => b.flow.State == VelocityGameState.LevelComplete, 240f, "L3 complete");
            Assert.That(pilot.lastAction, Is.EqualTo("emergency brake"), "stopped with BRAKE before the red zone");
            Assert.That(((VelocityLevel3HeadOnRescueObjective)b.levelManager.Root(2).Objective).MinimumGap, Is.GreaterThan(10f), "the trains never met");
            Assert.That(b.completePopup.NextLabel, Is.EqualTo("BEGIN FINAL ASSESSMENT"));
            VelocityFrameCapture.Save(b.headCamera, "07_level3_complete");

            pilot.quizAnswers = new[] { 1, 0, 2 };
            yield return Pilot(() => b.flow.State == VelocityGameState.FinalQuiz, 30f, "final quiz");
            Assert.IsTrue(b.quiz.Visible);
            StringAssert.Contains("QUESTION 1 OF 3", b.quiz.Header, "questions pop up one at a time");
            Assert.IsTrue(b.quiz.View(0).gameObject.activeSelf && !b.quiz.View(1).gameObject.activeSelf && !b.quiz.View(2).gameObject.activeSelf, "only the current question is shown");
            yield return Idle(30);
            VelocityFrameCapture.Save(b.headCamera, "08_quiz");
            yield return Pilot(() => b.flow.State == VelocityGameState.QuizResult, 30f, "quiz result");
            Assert.That(b.flow.LastScore, Is.EqualTo(2));
            yield return Pilot(() => b.flow.State == VelocityGameState.LevelBriefing, 30f, "review route");
            Assert.That(b.flow.ActiveLevel, Is.EqualTo(1), "2 correct -> unseen Level 2 variant");
            Assert.IsTrue(b.flow.Progress.IsComplete(0), "Level 1 completion preserved");
            Assert.IsFalse(b.flow.Progress.IsComplete(1));
            Assert.IsFalse(b.flow.Progress.IsComplete(2));
            Assert.IsFalse(b.flow.Progress.AllAnswered(), "previous quiz selections cleared");
            Assert.That(b.levelManager.ActiveVariantIndex, Is.Not.EqualTo(firstL2Variant), "never repeats the most recent variant");

            pilot.quizAnswers = new[] { 1, 1, 2 };
            yield return Pilot(() => b.flow.State == VelocityGameState.FinalQuiz, 480f, "second pass to quiz");
            yield return Pilot(() => b.flow.State == VelocityGameState.TopicComplete, 60f, "topic complete");
            Assert.That(b.flow.LastScore, Is.EqualTo(3));
            Assert.IsFalse(b.flow.RequestNextTopic(), "blank next-topic scene keeps the completion screen open");
            Assert.That(b.flow.State, Is.EqualTo(VelocityGameState.TopicComplete));
            VelocityFrameCapture.Save(b.headCamera, "09_topic_complete");
        }

        [UnityTest]
        public IEnumerator PlayerStandsOnTheRaisedPlatformAndCanOnlyStepAroundIt()
        {
            UseKeyboard();
            yield return null;
            Vector3 start = b.xrOrigin.position;
            Assert.That(start.y, Is.GreaterThan(15f), "the operator platform is raised high above the tracks");
            var table = GameObject.Find("Velocity_Root/UI/VelocityConsole").transform;
            Vector3 tableBefore = table.position;
            yield return WaitSim(2f, new VelocityCommand { walkForward = true });
            Vector3 moved = b.xrOrigin.position - start;
            Assert.That(moved.magnitude, Is.GreaterThan(0.5f), "W steps forward");
            Assert.That(Mathf.Abs(moved.x), Is.LessThanOrEqualTo(1.41f), "cannot walk off the platform");
            Assert.That(Mathf.Abs(moved.z), Is.LessThanOrEqualTo(1.41f), "cannot walk off the platform");
            Assert.That(b.xrOrigin.position.y, Is.EqualTo(start.y).Within(1e-3f));
            Assert.That(Vector3.Distance(table.position, tableBefore), Is.LessThan(1e-4f), "the table stays where it is");
            VelocityFrameCapture.Save(b.headCamera, "12_platform_view");
        }

        [UnityTest]
        public IEnumerator TableButtonsChangeTheChosenTrainsSpeed()
        {
            UseScripted();
            Time.timeScale = 3f;
            yield return Pilot(() => b.flow.State == VelocityGameState.LevelReady, 30f, "level 1 ready");
            var deck = Object.FindAnyObjectByType<VelocityControlDeck>();
            Assert.IsNotNull(deck, "the table has its button deck");
            deck.PlusB.Press(); deck.PlusB.Press(); deck.PlusB.Press();
            Assert.That(b.registry.SelectedId, Is.EqualTo(VelocityTrainId.B), "pressing B's button chooses Train B");
            Assert.That(b.trainB.TargetSpeed, Is.EqualTo(15f).Within(1e-4f), "+ adds 5 m/s per press in Level 1");
            deck.MinusB.Press();
            Assert.That(b.trainB.TargetSpeed, Is.EqualTo(10f).Within(1e-4f), "- removes 5 m/s");
            deck.PlusA.Press();
            Assert.That(b.registry.SelectedId, Is.EqualTo(VelocityTrainId.A));
            Assert.That(b.trainA.TargetSpeed, Is.EqualTo(5f).Within(1e-4f));
            Assert.That(b.trainB.TargetSpeed, Is.EqualTo(10f).Within(1e-4f), "Train B keeps its own speed");
            yield return new WaitForSeconds(0.5f);
            Assert.That(b.trainA.CurrentSpeed + b.trainB.CurrentSpeed, Is.EqualTo(0f).Within(1e-4f), "nothing moves before START");
            deck.StartButton.Press();
            yield return null;
            Assert.That(b.flow.State, Is.EqualTo(VelocityGameState.LevelRunning), "START starts the level");
            Assert.That(b.trainA.CurrentSpeed, Is.EqualTo(5f).Within(1e-3f), "Train A leaves at its set speed");
            Assert.That(b.trainB.CurrentSpeed, Is.EqualTo(10f).Within(1e-3f), "Train B leaves at its set speed");
            VelocityFrameCapture.Save(b.headCamera, "13_buttons_level1");
        }
        [UnityTest]
        public IEnumerator Level2EqualSpeedsCollideAtTheCrossingAndAreStoppedBeforeTouching()
        {
            UseScripted();
            Time.timeScale = 4f;
            yield return Pilot(() => b.flow.State == VelocityGameState.LevelBriefing && b.flow.ActiveLevel == 1, 180f, "level 2 briefing");
            yield return Press(new VelocityCommand { confirm = true });
            Assert.That(b.flow.State, Is.EqualTo(VelocityGameState.LevelReady));
            Assert.IsFalse(((VelocityLevel2DirectionDeliveryObjective)b.levelManager.ActiveObjective).Crossing.SignalsEnabled, "no signal in Level 2");
            var deck = Object.FindAnyObjectByType<VelocityControlDeck>();
            for (int i = 0; i < 5; i++) { deck.PlusA.Press(); deck.PlusB.Press(); }
            Assert.That(b.trainA.TargetSpeed, Is.EqualTo(10f).Within(1e-3f), "2 m/s per press in Level 2");
            Assert.That(b.trainB.TargetSpeed, Is.EqualTo(10f).Within(1e-3f));
            deck.StartButton.Press();
            yield return null;
            Assert.That(b.flow.State, Is.EqualTo(VelocityGameState.LevelRunning), b.flow.State == VelocityGameState.LevelFailed ? "failed: " + b.flow.LastFailure.Cause + " " + b.flow.LastFailure.Message : "");
            float limit = Time.realtimeSinceStartup + 60f;
            while (b.flow.State == VelocityGameState.LevelRunning && Time.realtimeSinceStartup < limit)
            {
                Feed(new VelocityCommand());
                yield return null;
            }
            Assert.That(b.flow.State, Is.EqualTo(VelocityGameState.LevelFailed), "equal speeds from equal distances meet at the crossing");
            Assert.That(b.flow.LastFailure.Cause, Is.EqualTo(VelocityFailureCause.CrossingConflict));            var boundsA = b.trainA.GetComponent<Collider>().bounds;
            var boundsB = b.trainB.GetComponent<Collider>().bounds;
            Assert.IsFalse(boundsA.Intersects(boundsB), "frozen before the trains touch");
            VelocityFrameCapture.Save(b.headCamera, "10_level2_crossing_failure");
        }
    }
}