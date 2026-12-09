using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TeachingAndLearning.StudentData;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TeachingAndLearning.UniformMotionVR.Tests
{
    public sealed class UniformMotionPlayModeTests
    {
        const string ScenePath = "Assets/Scenes/Unfirom_Motion.unity";
        UniformMotionSceneBindings b;
        UniformKeyboardDriver keyboard;
        UniformTestAutopilot pilot;
        InputSettings.BackgroundBehavior savedBackground;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode savedEditor;
#endif

        [UnitySetUp]
        public IEnumerator Load()
        {
            Time.timeScale = 1f;
            CurrentStudent.Set(null);   // a guest: no picker, nothing recorded
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            yield return null;
            b = Object.FindAnyObjectByType<UniformMotionSceneBindings>();
            Assert.IsNotNull(b, "UniformMotionSceneBindings missing in " + ScenePath);
            var s = InputSystem.settings;
            savedBackground = s.backgroundBehavior;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            savedEditor = s.editorInputBehaviorInPlayMode;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            keyboard = new UniformKeyboardDriver();
            pilot = new UniformTestAutopilot(b);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Time.timeScale = 1f;
            keyboard?.Dispose();
            CurrentStudent.Clear();
            keyboard = null;
            var s = InputSystem.settings;
            s.backgroundBehavior = savedBackground;
#if UNITY_EDITOR
            s.editorInputBehaviorInPlayMode = savedEditor;
#endif
            yield return null;
        }

        IEnumerator Press(Key key)
        {
            keyboard.Down(key);
            yield return null;
            keyboard.Up();
            yield return null;
        }

        IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        /// <summary>Lets the autopilot play (real key presses) until the condition holds.</summary>
        IEnumerator Play(Func<bool> until, float realSeconds, string what, Action perFrame = null)
        {
            float end = Time.realtimeSinceStartup + realSeconds;
            while (!until())
            {
                if (Time.realtimeSinceStartup > end)
                    Assert.Fail("Timed out waiting for " + what + " (state " + b.flow.State + ", level " + b.flow.ActiveLevel + ", last action '" + pilot.lastAction + "')");
                perFrame?.Invoke();
                var key = pilot.Next();
                if (key != Key.None) yield return Press(key);
                else yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SceneLoadsCleanlyWithOneCameraListenerEventSystemAndLevelRoot()
        {
            yield return null;
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
                foreach (var c in go.GetComponents<Component>()) Assert.IsNotNull(c, "missing script on " + go.name);
            int cams = 0;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude)) if (c.enabled) cams++;
            Assert.AreEqual(1, cams, "one active camera");
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(1, b.director.ActiveRootCount, "exactly one level root active");
            Assert.AreEqual(UniformMotionGameState.Introduction, b.flow.State);
            Assert.IsNotNull(b.inputRouter.Active, "an input source is active");
            Assert.IsFalse(b.inputRouter.UsingXR, "no headset: desktop fallback");
            Assert.IsTrue(b.inputRouter.Active is IUniformMotionInputSource);
            Assert.IsTrue(b.inputRouter.xrSourceBehaviour is IUniformMotionInputSource, "XR and desktop share the same semantic interface");
            Assert.IsTrue(b.briefingPanel.IsOpen);
            UniformFrameCapture.Save(b.headCamera, "00_introduction");
        }

        [UnityTest]
        public IEnumerator DesktopKeyboardCompletesEveryLevelQuizRemediationAndTopic()
        {
            Time.timeScale = 4f;
            pilot.failOnceInLevel[0] = true;
            pilot.quizCorrect = new[] { true, false, true };
            var captured = new HashSet<string>();
            string firstL1Variant = null;
            bool sawFailure = false;
            Action watch = () =>
            {
                var st = b.flow.State;
                var lvl = b.flow.ActiveLevel.Number();
                string key = null;
                if (st == UniformMotionGameState.Prediction && b.predictionPanel.IsVisible) key = "L" + lvl + "_prediction";
                else if (st == UniformMotionGameState.ReadyToLaunch && b.ballHandler.IsSocketed) key = "L" + lvl + "_ready";
                else if (st == UniformMotionGameState.AttemptRunning && b.coordinator.Elapsed > 0.8f) key = "L" + lvl + "_flight";
                else if (st == UniformMotionGameState.Demonstration && b.coordinator.Elapsed > 1.5f) key = "L" + lvl + "_demonstration";
                else if (st == UniformMotionGameState.AttemptEvaluating) key = "L" + lvl + "_evidence";
                else if (st == UniformMotionGameState.Feedback) key = "L" + lvl + "_failure";
                else if (st == UniformMotionGameState.LevelComplete) key = "L" + lvl + "_complete";
                else if (st == UniformMotionGameState.LevelBriefing) key = "L" + lvl + "_briefing";
                else if (st == UniformMotionGameState.FinalQuiz && b.quiz.AllAnswered) key = "quiz";
                else if (st == UniformMotionGameState.QuizResult) key = "quiz_result_" + b.flow.Progress.quizRounds;
                else if (st == UniformMotionGameState.TopicComplete) key = "topic_complete";
                if (st == UniformMotionGameState.Feedback && !sawFailure)
                {
                    sawFailure = true;
                    Assert.AreEqual(UniformFailureReason.WrongTime, b.flow.LastResult.Reason, "the deliberately wrong time is reported");
                    firstL1Variant = b.flow.Level.Variant.id;
                    pilot.NotifyFailure(UniformMotionLevelId.Level1StationaryTargets);
                }
                if (key != null && captured.Add(key)) UniformFrameCapture.Save(b.headCamera, key);
            };

            yield return Play(() => b.flow.State == UniformMotionGameState.Feedback, 60f, "Level 1 failure", watch);
            yield return Play(() => b.flow.State == UniformMotionGameState.LevelBriefing, 20f, "new Level 1 variant", watch);
            Assert.AreNotEqual(firstL1Variant, b.flow.Level.Variant.id, "a failure loads a different variant");
            yield return Play(() => b.flow.State == UniformMotionGameState.QuizResult, 400f, "first quiz result", watch);
            Assert.AreEqual(UniformAssessmentRoute.ReviewFromLevel2, b.flow.LastRoute, "2 correct -> review from Level 2");
            Assert.IsTrue(b.flow.Progress.levelComplete[2]);
            yield return Press(Key.Enter);
            yield return Frames(3);
            Assert.AreEqual(UniformMotionGameState.LevelBriefing, b.flow.State);
            Assert.AreEqual(UniformMotionLevelId.Level2ConstantVelocity, b.flow.ActiveLevel, "remediation starts at Level 2");
            Assert.IsTrue(b.flow.Progress.levelComplete[0], "Level 1 stays complete");
            Assert.IsFalse(b.flow.Progress.levelComplete[1]);
            pilot.quizCorrect = new[] { true, true, true };
            yield return Play(() => b.flow.State == UniformMotionGameState.TopicComplete, 400f, "topic complete", watch);
            Assert.AreEqual(UniformAssessmentRoute.TopicComplete, b.flow.LastRoute);
            Assert.IsTrue(b.topicCompletePanel.IsOpen, "blank next-topic scene keeps the Topic Complete panel open");
            yield return Frames(2);
            watch();
        }

        [UnityTest]
        public IEnumerator Level2TargetMovesUniformlyAndEvidenceMatchesTheModel()
        {
            Time.timeScale = 2f;
            Assert.IsTrue(b.flow.JumpFromIntroduction(UniformMotionLevelId.Level2ConstantVelocity));
            yield return Press(Key.Enter);
            Assert.AreEqual(UniformMotionGameState.Demonstration, b.flow.State);
            var v = b.flow.Level.Variant;
            var target = b.targetPool.Rail;
            var samples = new List<Vector3>();
            var times = new List<float>();
            float start = b.coordinator.RunStart;
            while (b.flow.State == UniformMotionGameState.Demonstration)
            {
                samples.Add(target.Position);
                times.Add(b.clock.Time - start);
                yield return null;
            }
            Assert.That(samples.Count, Is.GreaterThan(10));
            Vector3 p0 = b.rail.WorldPoint(v.x0);
            Vector3 dir = b.rail.Geometry.RailDirection;
            float lastAlong = float.NegativeInfinity;
            for (int i = 0; i < samples.Count; i++)
            {
                Vector3 expected = p0 + dir * v.velocity * Mathf.Min(times[i], v.observeSeconds);
                Assert.That(Vector3.Distance(samples[i], expected), Is.LessThan(0.02f), "sample " + i + " follows x = x0 + vt");
                Assert.That(samples[i].y, Is.EqualTo(b.settings.laneHeight).Within(1e-4f), "constant height");
                float along = Vector3.Dot(samples[i] - p0, dir) * Mathf.Sign(v.velocity);
                Assert.That(along, Is.GreaterThanOrEqualTo(lastAlong - 1e-4f), "never reverses");
                lastAlong = along;
            }
            Assert.AreEqual(UniformMotionGameState.Prediction, b.flow.State);
            Assert.IsTrue(target.IsHidden, "target exits/hides after the observed run");
            int expectedPrints = Mathf.FloorToInt(v.observeSeconds) + 1;
            Assert.AreEqual(expectedPrints, b.breadcrumbs.VisibleFootprints);
            for (int k = 1; k < expectedPrints; k++)
                Assert.That(Vector3.Distance(b.breadcrumbs.FootprintPosition(k), b.breadcrumbs.FootprintPosition(k - 1)), Is.EqualTo(Mathf.Abs(v.velocity)).Within(1e-3f), "equal distance in equal time");
            Assert.That(b.graph.TargetSlope(), Is.EqualTo(v.velocity).Within(0.05f), "graph slope = velocity");
            float frozen = b.clock.Time;
            yield return Frames(10);
            Assert.AreEqual(frozen, b.clock.Time, "feature clock pauses while the learner predicts");
            UniformFrameCapture.Save(b.headCamera, "check_L2_after_demonstration");
        }

        [UnityTest]
        public IEnumerator Level3HidesAnswerAndALuckyNearHitWithAWrongMarkerFails()
        {
            Time.timeScale = 3f;
            Assert.IsTrue(b.flow.JumpFromIntroduction(UniformMotionLevelId.Level3FutureInterception));
            yield return Press(Key.Enter);
            Assert.AreEqual(UniformMotionGameState.Prediction, b.flow.State);
            var l3 = (UniformRailLevelControllerBase)b.flow.Level;
            var v = l3.Variant;
            Assert.IsFalse(b.correctReveal.HasValue, "correct position hidden before commitment");
            Assert.AreEqual(0, b.breadcrumbs.VisibleFootprints, "0/1/2/3 s samples hidden before commitment");
            float wrong = v.CorrectPosition + (v.CorrectPosition < 6f ? 0.5f : -0.5f);
            b.flow.RequestMarker(wrong);
            yield return Press(Key.Enter);
            Assert.AreEqual(UniformMotionGameState.ReadyToLaunch, b.flow.State);
            yield return Press(Key.E);
            yield return Press(Key.E);
            Assert.IsTrue(b.ballHandler.IsSocketed);
            yield return Press(Key.Enter);
            Assert.AreEqual(UniformMotionGameState.AttemptRunning, b.flow.State);
            var ballSeg = b.coordinator.BallSegment;
            var targetSeg = b.coordinator.TargetSegment;
            Assert.AreEqual(ballSeg.StartTime, targetSeg.StartTime, "ball and target start on the same clock event");
            float end = Time.realtimeSinceStartup + 30f;
            while (b.flow.State == UniformMotionGameState.AttemptRunning && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(UniformMotionGameState.Feedback, b.flow.State);
            Assert.AreEqual(UniformFailureReason.WrongMarker, b.flow.LastResult.Reason, "0.5 m off fails even though the ball may touch the rim");
            Assert.IsTrue(b.correctReveal.HasValue, "reveal appears after resolution");
            Assert.That(b.correctReveal.Coordinate, Is.EqualTo(v.CorrectPosition).Within(1e-4f));
            UniformFrameCapture.Save(b.headCamera, "check_L3_wrong_marker_feedback");
            string oldId = v.id;
            yield return Press(Key.Enter);
            yield return Frames(2);
            Assert.AreEqual(UniformMotionGameState.LevelBriefing, b.flow.State);
            var nv = b.flow.Level.Variant;
            Assert.AreNotEqual(oldId, nv.id, "new same-level variant");
            Assert.AreEqual(UniformMotionLevelId.Level3FutureInterception, nv.level);
            Assert.IsFalse(b.correctReveal.HasValue, "previous answer is not shown for the new challenge");
        }

        [UnityTest]
        public IEnumerator PauseStopsTheFeatureClockWhileItsButtonsStayPressable()
        {
            Time.timeScale = 2f;
            Assert.IsTrue(b.flow.JumpFromIntroduction(UniformMotionLevelId.Level2ConstantVelocity));
            yield return Press(Key.Enter);
            yield return Frames(15);
            Assert.AreEqual(UniformMotionGameState.Demonstration, b.flow.State);
            yield return Press(Key.P);
            Assert.AreEqual(UniformMotionGameState.Paused, b.flow.State);
            Assert.IsTrue(b.pausePanel.IsOpen);
            float t = b.clock.Time;
            Vector3 p = b.targetPool.Rail.Position;
            yield return Frames(20);
            Assert.AreEqual(t, b.clock.Time);
            Assert.AreEqual(p, b.targetPool.Rail.Position, "no motion while paused");
            Assert.AreEqual(1f * 2f, Time.timeScale, "global time scale untouched");
            bool before = b.flow.Progress.generousTolerance;
            b.pausePanel.generousButton.Press();
            Assert.AreNotEqual(before, b.flow.Progress.generousTolerance, "modal UI stays live");
            UniformFrameCapture.Save(b.headCamera, "check_pause");
            b.pausePanel.primaryButton.Press();
            yield return Frames(3);
            Assert.AreEqual(UniformMotionGameState.Demonstration, b.flow.State);
            Assert.Greater(b.clock.Time, t);
        }

        [UnityTest]
        public IEnumerator BallGlidesSmoothlyIntoHandAndLauncherAndHandsSmoothJitter()
        {
            Assert.IsTrue(b.flow.JumpFromIntroduction(UniformMotionLevelId.Level1StationaryTargets));
            yield return Press(Key.Enter);
            Assert.AreEqual(UniformMotionGameState.Prediction, b.flow.State);
            var ball = b.ballHandler.Current;
            yield return Press(Key.E);
            Assert.AreEqual(UniformBallState.Held, ball.State);
            Assert.IsTrue(ball.IsSettling, "ball glides into the hand instead of snapping");
            Assert.That(ball.transform.localPosition.magnitude, Is.GreaterThan(0.01f));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(ball.IsSettling);
            Assert.That(ball.transform.localPosition.magnitude, Is.LessThan(1e-3f), "arrives exactly in the hand");
            yield return Press(Key.E);
            Assert.AreEqual(UniformBallState.Socketed, ball.State);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(Vector3.Distance(ball.Position, b.launcher.Muzzle), Is.LessThan(1e-3f), "settles exactly at the muzzle");

            // jittery tracked pose -> smoothed visual moves much less than the raw target
            var raw = new GameObject("rawPose").transform;
            var vis = new GameObject("smoothVisual").AddComponent<UniformSmoothFollow>();
            vis.Target = raw;
            vis.Snap();
            float rawPath = 0f, visPath = 0f;
            Vector3 lastRaw = raw.position, lastVis = vis.transform.position;
            for (int i = 0; i < 60; i++)
            {
                raw.position = new Vector3((i % 2 == 0 ? 1f : -1f) * 0.004f, 1f, 0.3f);
                yield return new WaitForSecondsRealtime(1f / 90f);
                rawPath += Vector3.Distance(raw.position, lastRaw);
                visPath += Vector3.Distance(vis.transform.position, lastVis);
                lastRaw = raw.position;
                lastVis = vis.transform.position;
            }
            Assert.That(visPath, Is.LessThan(rawPath * 0.8f), "jitter is damped");
            raw.position = new Vector3(0.1f, 1f, 0.3f);
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(Vector3.Distance(vis.transform.position, raw.position), Is.LessThan(0.002f), "follows the real hand without lasting lag");
            Object.Destroy(raw.gameObject);
            Object.Destroy(vis.gameObject);
        }

        [UnityTest]
        public IEnumerator PlayerWalksTurnsAndTeleportsAndThePanelsFollow()
        {
            var loco = b.locomotion;
            Assert.IsNotNull(loco, "locomotion wired");
            Vector3 start = loco.HeadFloor;
            keyboard.Down(Key.W);
            yield return new WaitForSecondsRealtime(0.5f);
            keyboard.Up();
            yield return null;
            Assert.That(loco.HeadFloor.z - start.z, Is.GreaterThan(0.3f), "W walks forward");
            keyboard.Down(Key.W);
            yield return new WaitForSecondsRealtime(3f);
            keyboard.Up();
            yield return null;
            Assert.That(loco.HeadFloor.z, Is.LessThanOrEqualTo(2.06f), "kept on the deck (no walking into the lake)");
            Assert.IsTrue(loco.IsWalkable(loco.HeadFloor));

            UniformTeleportSurface board = null;
            foreach (var s in Object.FindObjectsByType<UniformTeleportSurface>(FindObjectsInactive.Exclude)) if (s.transform.parent.name == "BoardwalkLeft") board = s;
            Assert.IsNotNull(board, "boardwalk teleport surface");
            Vector3 spot = board.transform.position;
            board.Press(spot);
            yield return null;
            Assert.That(Vector3.Distance(loco.HeadFloor, new Vector3(spot.x, loco.HeadFloor.y, spot.z)), Is.LessThan(0.05f), "teleported onto the boardwalk");

            float fixedYaw = b.hudFollower.FrameYaw;
            loco.RotateAroundHead(180f);
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(b.hudFollower.FrameYaw, fixedYaw)), Is.LessThan(0.5f), "panels stay fixed in the world (they do not float after the head)");
            // a popup that opens while the player looks away is put in front of them
            b.hudFollower.Recenter(false);
            yield return null;
            var head = b.headCamera.transform;
            Vector3 f = head.forward; f.y = 0f;
            float headYaw = Quaternion.LookRotation(f).eulerAngles.y;
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(b.hudFollower.FrameYaw, headYaw)), Is.LessThan(3f), "panels re-centred in front of the turned player");
            Vector3 toPanel = b.briefingPanel.transform.position - head.position;
            Assert.That(Vector3.Dot(toPanel.normalized, head.forward), Is.GreaterThan(0.6f), "the open popup is in front, not behind");
            UniformFrameCapture.Save(b.headCamera, "check_travel_boardwalk_turned");
            Assert.AreEqual(UniformMotionGameState.Introduction, b.flow.State);
            yield return Press(Key.Enter);
            Assert.AreEqual(UniformMotionGameState.LevelBriefing, b.flow.State, "UI still works after travelling");
        }

        [UnityTest]
        public IEnumerator SweptDetectionCatchesATargetCrossedWithinOneStep()
        {
            yield return null;
            var target = b.targetPool.Stand(1);
            target.Relocate(new Vector3(0f, 1.2f, 6f), UniformTargetVisualState.Solid);
            yield return null;
            Assert.IsTrue(b.hitDetector.Sweep(new Vector3(0f, 1.2f, 1f), new Vector3(0f, 1.2f, 11f), 0.1f, out var sensor, out float f), "a 10 m step through the target is detected");
            Assert.AreEqual(target, sensor.Target);
            Assert.That(f, Is.EqualTo((5f - 0.1f - 0.035f) / 10f).Within(0.02f));
            Assert.IsFalse(b.hitDetector.Sweep(new Vector3(1.5f, 1.2f, 1f), new Vector3(1.5f, 1.2f, 11f), 0.1f, out _, out _), "a parallel path 1.5 m to the side misses");
        }

        [UnityTest]
        public IEnumerator ReleaseVelocityAndGravityCannotChangeTheGuidedFlight()
        {
            Time.timeScale = 2f;
            Assert.IsTrue(b.flow.JumpFromIntroduction(UniformMotionLevelId.Level1StationaryTargets));
            yield return Press(Key.Enter);
            var l1 = (UniformMotionLevel01Controller)b.flow.Level;
            yield return Press(l1.CorrectDisplayIndex == 0 ? Key.Digit1 : l1.CorrectDisplayIndex == 1 ? Key.Digit2 : l1.CorrectDisplayIndex == 2 ? Key.Digit3 : Key.Digit4);
            yield return Press(Key.Enter);
            yield return Press(Key.E);
            var ball = b.ballHandler.Current;
            var rb = ball.GetComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.linearVelocity = new Vector3(0f, 6f, 4f);
            yield return Press(Key.E);
            Assert.IsTrue(rb.isKinematic && !rb.useGravity, "socketing discards the release velocity");
            yield return Press(Key.Enter);
            Assert.AreEqual(UniformMotionGameState.AttemptRunning, b.flow.State);
            var seg = b.coordinator.BallSegment;
            Assert.That(seg.Speed, Is.EqualTo(l1.Variant.ballSpeed).Within(1e-4f), "prescribed speed only");
            Vector3 dir = seg.Velocity.normalized;
            while (b.flow.State == UniformMotionGameState.AttemptRunning && ball.State == UniformBallState.Flying)
            {
                Vector3 p = ball.Position;
                Assert.That(p.y, Is.EqualTo(b.settings.laneHeight).Within(1e-4f), "level flight");
                Vector3 off = p - seg.Origin;
                Assert.That(Vector3.Cross(off, dir).magnitude, Is.LessThan(1e-3f), "collinear with the launch direction");
                Assert.That(Vector3.Distance(p, seg.Evaluate(b.clock.Time)), Is.LessThan(1e-4f), "position from the shared clock");
                yield return null;
            }
            float end = Time.realtimeSinceStartup + 10f;
            while (b.flow.State == UniformMotionGameState.AttemptRunning && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(b.flow.LastResult.Success, "correct time + hit passes: " + b.flow.LastResult.Reason);
            Assert.That(b.flow.LastResult.HitTime, Is.EqualTo(l1.Variant.CorrectTime).Within(0.05f), "arrival time = d / v");
        }
    }
}