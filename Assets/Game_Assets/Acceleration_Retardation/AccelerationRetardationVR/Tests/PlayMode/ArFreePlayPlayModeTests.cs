using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace TeachingAndLearning.AccelerationRetardation.Tests
{
    /// <summary>The scene contract and the free-play flow: scripted success, failure with rescue, blast and the return to Level 1, the Level 2 alert, locomotion and the explosion.</summary>
    public sealed class ArFreePlayPlayModeTests
    {
        static readonly string[] RequiredNodes =
        {
            "Environment", "Environment/LaunchZone/LaunchRocket", "Environment/LandingZone/LandingRocket",
            "PlayerStation/XR Origin/Camera Offset/Look Pivot (desktop)/Main Camera", "PlayerStation/Desktop Fallback Rig", "PlayerStation/TeleportPoints",
            "ControlConsole/VelocityDial", "ControlConsole/BrakeLever", "ControlConsole/ButtonRow/StartButton",
            "WorldUI/TitleBoard", "WorldUI/InstructionBoard", "WorldUI/MissionHUD", "WorldUI/SpeedTimeGraph",
            "FreePlayUI/MissionCardPanel", "FreePlayUI/RescuePanel", "FreePlayUI/MessagePanel",
            "Systems/GameBootstrap", "Systems/LevelDirector", "Systems/RocketSimulation", "Systems/InputRouter", "Systems/ExplosionFX", "Systems/PlayerLocomotion", "Lighting/DirectionalLight"
        };

        ArPlayModePilot p;

        [TearDown] public void TearDown() { if (p != null) p.Cleanup(); }

        [UnityTest, Timeout(300000)]
        public IEnumerator LoadedScene_HasNoMissingScripts_OneCameraListenerEventSystem_AndTheRequiredHierarchy()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.ReachCard();
            int missing = 0, objects = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                objects++;
                foreach (var c in t.GetComponents<Component>()) if (c == null) missing++;
            }
            Assert.Greater(objects, 100);
            Assert.AreEqual(0, missing, "no missing scripts in the loaded scene");
            Assert.AreEqual(1, Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "exactly one camera");
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "exactly one AudioListener");
            Assert.AreEqual(1, Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "exactly one EventSystem");
            var root = GameObject.Find("AccelerationRetardation_Root");
            Assert.IsNotNull(root);
            var absent = new List<string>();
            foreach (var n in RequiredNodes) if (root.transform.Find(n) == null) absent.Add(n);
            Assert.IsEmpty(absent, "required hierarchy nodes missing: " + string.Join(", ", absent.ToArray()));
            Assert.IsTrue(p.fp.card.IsShown, "the mission card is showing at the start");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Level1_ScriptedSuccess_TheAnswerFromTheCardReachesTheTarget_AndNextLevelOpens()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.ReachCard();
            Assert.AreEqual(1, p.director.Level);
            var v = p.director.Variant;
            StringAssert.Contains("MASS", p.fp.card.body.text);
            p.router.Raise(ArControlAction.DialUp);                       // the arrow key moves the dial one step
            Assert.AreEqual(20, p.console.dial.Value);
            yield return p.FlyLevel1(p.Answer);
            Assert.AreEqual(ArMissionPhase.Success, p.Phase);
            Assert.IsTrue(p.director.LastResult.Success, p.director.LastResult.Outcome.ToString());
            Assert.AreEqual(v.targetHeight, p.director.LastResult.Distance, 0.5);
            StringAssert.Contains("LEVEL 1 COMPLETE", p.fp.message.CurrentTitle);
            StringAssert.Contains("speeding up", p.fp.message.CurrentBody);
            StringAssert.Contains("Mass does not change", p.fp.message.CurrentBody);
            Assert.Greater(p.recorder.Count, 10, "telemetry was recorded");
            p.router.Raise(ArControlAction.StartConfirm);
            yield return p.ReachCard();
            Assert.AreEqual(2, p.director.Level);
            Assert.AreEqual(ArMissionKind.Cruise, p.director.Variant.kind);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Level1_ScriptedFailure_ShowsTheRescueQuestion_ACorrectAnswerSavesTheAttemptWithoutUsingAChance()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.ReachCard();
            var before = p.director.Variant;
            yield return p.FlyLevel1(p.WrongPick);
            Assert.AreEqual(ArMissionPhase.Rescue, p.Phase);
            Assert.IsFalse(p.director.LastResult.Success);
            Assert.IsTrue(p.fp.rescue.IsShown);
            Assert.IsTrue(p.director.RescueTimer.IsRunning);
            Assert.AreEqual(10.0, p.director.RescueTimer.Duration, 0.0);
            p.AnswerRescue(true);
            yield return null;
            Assert.AreEqual(ArRescueTimer.State.Saved, p.director.RescueTimer.Current);
            StringAssert.Contains("RESCUE SUCCESSFUL", p.fp.message.CurrentTitle);
            Assert.AreEqual(2, p.director.Chances.ChancesLeft, "no chance was used");
            p.router.Raise(ArControlAction.StartConfirm);
            yield return p.ReachCard();
            Assert.AreSame(before, p.director.Variant, "the same mission again");
            Assert.AreEqual(1, p.director.Level);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Level1_TwoFailedChances_BlastTheRocket_AndTheGameReturnsToLevelOne()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.ReachCard();
            yield return p.FlyLevel1(p.WrongPick);
            p.AnswerRescue(false);
            yield return null; yield return null;
            Assert.AreEqual(ArMissionPhase.Failed, p.Phase, "the first miss has no blast");
            Assert.AreEqual(0, p.director.BlastCount);
            Assert.AreEqual(1, p.director.Chances.ChancesLeft);
            p.router.Raise(ArControlAction.StartConfirm);
            yield return p.ReachCard();
            yield return p.FlyLevel1(p.WrongPick);
            Assert.AreEqual(ArMissionPhase.Rescue, p.Phase);
            // let the ten seconds run out instead of answering
            Time.timeScale = 20f;
            yield return p.WaitUntil(() => p.Phase == ArMissionPhase.Blast, 30f, "rescue timeout");
            Time.timeScale = 1f;
            Assert.AreEqual(1, p.director.BlastCount);
            Assert.IsTrue(p.director.LastBlastWasFinal);
            Assert.GreaterOrEqual(p.explosion.PlayCount, 1, "the explosion played");
            Assert.IsFalse(p.rocketView.ActiveRocket.activeSelf, "the rocket is gone");
            StringAssert.Contains("BACK TO LEVEL 1", p.fp.message.CurrentTitle);
            p.router.Raise(ArControlAction.StartConfirm);
            yield return p.ReachCard();
            Assert.AreEqual(1, p.director.Level);
            Assert.AreEqual(2, p.director.Chances.ChancesLeft);
            Assert.IsTrue(p.rocketView.ActiveRocket.activeSelf, "a new rocket is on the pad");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Level2_WrongSpeed_RaisesTheAlert_FixingTheDialInTimeReachesTheTargetAltitude()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.CompleteLevel1();
            var v = p.director.Variant;
            Assert.AreEqual(ArMissionKind.Cruise, v.kind);
            yield return p.FlyLevel2(false);
            yield return p.WaitUntil(() => p.Phase == ArMissionPhase.Alert, 30f, "alert");
            Time.timeScale = 1f;
            Assert.IsTrue(p.fp.rescue.IsShown);
            StringAssert.Contains("LAUNCH IS FAILING", p.fp.rescue.title.text);
            StringAssert.Contains("CHANGE THE SPEED", p.fp.rescue.title.text);
            Assert.AreEqual("10", p.fp.rescue.countdown.text);
            // the alert fired on the exact step: the altitude is hover + pick x check time
            double expected = ArFreePlayRules.L2AltitudeAtAlert(p.director.Pick, v);
            Assert.AreEqual(expected, p.sim.Current.Distance, 1e-6);
            int fix = (int)System.Math.Round(p.director.RecoverySpeed);
            p.director.SetPick(fix);
            p.router.Raise(ArControlAction.StartConfirm);
            Assert.AreEqual(ArMissionPhase.Flying, p.Phase);
            Time.timeScale = 6f;
            yield return p.WaitUntil(() => p.Phase == ArMissionPhase.Success, 60f, "level 2 success after the fix");
            Time.timeScale = 1f;
            Assert.IsTrue(p.director.LastResult.Success);
            Assert.AreEqual(v.targetHeight, p.director.LastResult.Distance, 0.5);
            Assert.IsTrue(p.director.UsedFix);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Level2_AlertNotFixedInTenSeconds_BlastsTheRocket()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.CompleteLevel1();
            yield return p.FlyLevel2(false);
            yield return p.WaitUntil(() => p.Phase == ArMissionPhase.Alert, 30f, "alert");
            Time.timeScale = 20f;
            yield return p.WaitUntil(() => p.Phase == ArMissionPhase.Blast, 30f, "blast");
            Time.timeScale = 1f;
            Assert.AreEqual(1, p.director.BlastCount);
            Assert.IsFalse(p.director.LastBlastWasFinal, "the first lost rocket leaves one chance");
            Assert.AreEqual(1, p.director.Chances.ChancesLeft);
            Assert.GreaterOrEqual(p.explosion.PlayCount, 1);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Locomotion_ThumbstickWalkingMovesTheRig_StaysInsideTheDeck_AndLeavingTheConsoleRemovesReach()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.ReachCard();
            var cam = Camera.main.transform;
            // The bridge's own Update (order -90, before locomotion at -60) reads the real keyboard every frame and would
            // overwrite the scripted stick with "no keys" whenever a keyboard is attached: drive it by hand only.
            p.desktop.enabled = false;
            Vector3 start = p.locomotion.HeadLocal;
            for (float w = 0f; w < 1.5f; w += Time.unscaledDeltaTime) { p.desktop.Process(new ArDesktopInputBridge.Frame { Move = new Vector2(1f, 0f) }); yield return null; }
            p.desktop.Process(new ArDesktopInputBridge.Frame());
            Vector3 moved = p.locomotion.HeadLocal;
            Assert.Greater(moved.x - start.x, 1.0f, "the rig moved right");
            Assert.IsFalse(p.locomotion.InReach, "walked away from the console");
            Assert.IsFalse(p.router.consoleInReach);
            for (float w = 0f; w < 6f; w += Time.unscaledDeltaTime) { p.desktop.Process(new ArDesktopInputBridge.Frame { Move = new Vector2(1f, 0f) }); yield return null; }
            Assert.LessOrEqual(p.locomotion.HeadLocal.x, p.locomotion.maxX + 0.01f, "the invisible boundary holds");
            for (float w = 0f; w < 3f; w += Time.unscaledDeltaTime) { p.desktop.Process(new ArDesktopInputBridge.Frame { Move = new Vector2(0f, 1f) }); yield return null; }
            Assert.LessOrEqual(p.locomotion.HeadLocal.z, p.locomotion.maxZ + 0.01f, "cannot walk into the console body");
            p.desktop.Process(new ArDesktopInputBridge.Frame());
            p.router.Raise(ArControlAction.Recenter);
            yield return null;
            Assert.IsTrue(p.locomotion.InReach, "recentre returns to the console");
            p.desktop.enabled = true;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Locomotion_TeleportPoints_MoveTheHead_AndTheMovementOptionCanTurnThemOff()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.ReachCard();
            Assert.GreaterOrEqual(p.locomotion.teleportPoints.Length, 4);
            var target = p.locomotion.teleportPoints[1];
            Assert.IsTrue(target.Interactable);
            target.OnPressed();
            yield return p.WaitUntil(() => !p.locomotion.IsBlinking, 5f, "teleport blink");
            Vector3 head = p.locomotion.HeadLocal;
            Vector3 local = p.locomotion.station.InverseTransformPoint(target.transform.position);
            Assert.AreEqual(local.x, head.x, 0.05f); Assert.AreEqual(local.z, head.z, 0.05f);
            Assert.AreEqual(1, p.locomotion.TeleportCount);
            p.director.Settings.locomotion = ArLocomotionMode.Smooth;
            yield return null;
            Assert.IsFalse(target.Interactable, "teleport is off in the Smooth setting");
            p.director.Settings.locomotion = ArLocomotionMode.Teleport;
            p.desktop.Process(new ArDesktopInputBridge.Frame { Move = new Vector2(0f, -1f) });
            Vector3 before = p.locomotion.HeadLocal;
            yield return null; yield return null;
            Assert.AreEqual(before.z, p.locomotion.HeadLocal.z, 0.001f, "no smooth walking in the Teleport setting");
            p.desktop.Process(new ArDesktopInputBridge.Frame());
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Explosion_IsOnePulseOfLight_NotAStrobe_AndPlaysProceduralAudio()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.ReachCard();
            var audio = Object.FindAnyObjectByType<ArProceduralAudioService>();
            Assert.IsNotNull(audio.Explosion);
            p.explosion.Play(new Vector3(0f, 12f, 8f), 4f, 99);
            Assert.IsTrue(p.explosion.IsPlaying);
            int turns = 0; float last = 0f, prevDelta = 0f;
            float peak = 0f;
            for (int i = 0; i < 150; i++)
            {
                yield return null;
                float f = p.explosion.FlashIntensity;
                peak = Mathf.Max(peak, f);
                float d = f - last;
                if (Mathf.Abs(d) > 1e-4f && Mathf.Abs(prevDelta) > 1e-4f && Mathf.Sign(d) != Mathf.Sign(prevDelta)) turns++;
                if (Mathf.Abs(d) > 1e-4f) prevDelta = d;
                last = f;
            }
            Assert.Greater(peak, 0.5f, "there is a flash");
            Assert.LessOrEqual(turns, 1, "one rise and one fall, never a strobe");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Level3_LandsSafelyOnTheDuskField_AndShowsTopicComplete()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.CompleteLevel1();
            yield return p.FlyLevel2(true);
            Assert.AreEqual(ArMissionPhase.Success, p.Phase);
            p.router.Raise(ArControlAction.StartConfirm);
            yield return p.ReachCard();
            Assert.AreEqual(3, p.director.Level);
            Assert.IsTrue(p.environment.IsLandingMode, "Level 3 is on the dusk landing field");
            yield return p.PlayLanding();
            Assert.AreEqual(ArMissionPhase.TopicComplete, p.Phase, p.director.LastResult != null ? p.director.LastResult.Outcome.ToString() : string.Empty);
            StringAssert.Contains("TOPIC COMPLETE", p.fp.message.CurrentTitle);
            Assert.IsTrue(p.director.LastResult.Success);
            Assert.LessOrEqual(p.director.LastResult.ContactSpeed, 2.0 + 1e-9);
            Assert.IsNotEmpty(p.director.LastGatewayStatus);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Level3_HardImpact_BlastsTheRocket_AfterTheRescueQuestionIsMissed()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.CompleteLevel1();
            yield return p.FlyLevel2(true);
            p.router.Raise(ArControlAction.StartConfirm);
            yield return p.ReachCard();
            p.router.Raise(ArControlAction.StartConfirm);                      // never touch the brake
            Time.timeScale = 6f;
            yield return p.WaitUntil(() => p.Phase == ArMissionPhase.Rescue, 60f, "failed landing");
            Time.timeScale = 1f;
            Assert.IsFalse(p.director.LastResult.Success);
            p.AnswerRescue(false);
            yield return null; yield return null;
            Assert.AreEqual(ArMissionPhase.Blast, p.Phase);
            Assert.AreEqual(1, p.director.BlastCount);
            Assert.IsFalse(p.director.LastBlastWasFinal);
        }
    }
}