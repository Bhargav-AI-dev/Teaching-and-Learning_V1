using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TeachingAndLearning.AccelerationRetardation.Tests
{
    /// <summary>Writes seat-view renders (Work/Acceleration/renders/v2_*.png) of the key moments for visual review.</summary>
    [Category("Capture")]
    public sealed class ArCapturePlayModeTests
    {
        ArPlayModePilot p;

        [TearDown] public void TearDown() { if (p != null) p.Cleanup(); }

        IEnumerator Freeze(string name)
        {
            float ts = Time.timeScale;
            Time.timeScale = 0f;
            yield return null; yield return null;
            p.Shot(name);
            Time.timeScale = ts;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureLevelOneAndTwo()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.ReachCard();
            yield return null; yield return null;
            p.Shot("v2_01_L1_choice_card");
            p.director.SetPick(p.Answer);
            yield return null;
            p.router.Raise(ArControlAction.StartConfirm);
            Time.timeScale = 3f;
            var v = p.director.Variant;
            yield return p.WaitUntil(() => p.sim.Current.Time >= v.durationSeconds * 0.55, 30f, "L1 mid flight");
            yield return Freeze("v2_02_L1_launch");
            Time.timeScale = 6f;
            yield return p.WaitUntil(() => p.Phase == ArMissionPhase.Success, 60f, "L1 success");
            Time.timeScale = 1f;
            yield return null; yield return null;
            p.Shot("v2_03_L1_success");
            p.router.Raise(ArControlAction.StartConfirm);
            yield return p.ReachCard();
            p.Shot("v2_04_L2_card");
            p.router.Raise(ArControlAction.StartConfirm);
            Time.timeScale = 4f;
            yield return p.WaitUntil(() => p.Phase == ArMissionPhase.Hover, 60f, "L2 hover");
            Time.timeScale = 1f;
            var v2 = p.director.Variant;
            int answer = (int)System.Math.Round(ArFreePlayRules.L2AnswerVelocity(v2));
            p.director.SetPick(answer > 10 ? answer - 10 : answer + 10);
            yield return null; yield return null; yield return null;
            p.Shot("v2_05_L2_hover_dial_graph");
            p.router.Raise(ArControlAction.StartConfirm);
            Time.timeScale = 4f;
            yield return p.WaitUntil(() => p.Phase == ArMissionPhase.Alert, 60f, "L2 alert");
            Time.timeScale = 1f;
            float t = 0f;
            while (t < 2.0f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return Freeze("v2_06_L2_alert_countdown");
            Assert.AreEqual(ArMissionPhase.Alert, p.Phase);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureRescueAndExplosion()
        {
            p = new ArPlayModePilot();
            yield return p.Load(false);
            yield return p.ReachCard();
            yield return p.FlyLevel1(p.WrongPick);
            yield return p.WaitUntil(() => p.Phase == ArMissionPhase.Rescue, 30f, "rescue");
            float t = 0f;
            while (t < 1.5f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return Freeze("v2_07_rescue_question");
            p.AnswerRescue(true);
            yield return p.WaitUntil(() => p.Phase == ArMissionPhase.Rescue && p.fp.message.IsShown, 10f, "rescued message");
            yield return null; yield return null;
            p.Shot("v2_08_rescued_message");
            p.router.Raise(ArControlAction.StartConfirm);
            yield return p.ReachCard();
            p.director.skipDelays = true;
            p.director.Chances.RegisterFailure();                          // last chance, then a miss blasts
            yield return p.FlyLevel1(p.WrongPick);
            p.director.skipDelays = false;
            p.AnswerRescue(false);
            yield return p.WaitUntil(() => p.Phase == ArMissionPhase.Blast, 20f, "blast");
            t = 0f;
            while (t < 0.45f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return Freeze("v2_09_explosion");
            t = 0f;
            while (t < 4f && !p.fp.message.IsShown) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null; yield return null;
            p.Shot("v2_10_rocket_lost_message");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureLandingAndTopicComplete()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.CompleteLevel1();
            yield return p.FlyLevel2(true);
            p.router.Raise(ArControlAction.StartConfirm);
            yield return p.ReachCard();
            yield return null; yield return null;
            p.Shot("v2_11_L3_card");
            var v = p.director.Variant; var def = p.director.Definition;
            Time.timeScale = 4f;
            p.router.Raise(ArControlAction.StartConfirm);
            p.router.brakeLever.SetValue((float)ArMissionControlMapper.LeverForAcceleration(def, v, v.targetAcceleration));
            yield return p.WaitUntil(() => p.sim.Current.Time >= 3.0, 30f, "L3 3 s");
            yield return Freeze("v2_12_L3_landing_descent");
            Time.timeScale = 4f;
            yield return p.WaitUntil(() => p.sim.Current.Time >= v.durationSeconds - 1e-6, 30f, "braking end");
            double remaining = v.LandingStartDistance - p.sim.Current.Distance;
            double needed = (1.0 - p.sim.Current.Speed * p.sim.Current.Speed) / (2.0 * remaining);
            p.router.brakeLever.SetValue((float)ArMissionControlMapper.LeverForAcceleration(def, v, needed));
            yield return p.WaitUntil(() => p.Phase == ArMissionPhase.TopicComplete, 60f, "topic complete");
            Time.timeScale = 1f;
            yield return null; yield return null;
            p.Shot("v2_13_topic_complete");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureWalkAround()
        {
            p = new ArPlayModePilot();
            yield return p.Load();
            yield return p.ReachCard();
            var tp = p.locomotion.teleportPoints[2];
            tp.OnPressed();
            yield return p.WaitUntil(() => !p.locomotion.IsBlinking, 5f, "teleport");
            yield return null; yield return null;
            p.Shot("v2_14_walk_right_deck");
            p.locomotion.teleportPoints[3].OnPressed();
            yield return p.WaitUntil(() => !p.locomotion.IsBlinking, 5f, "teleport");
            yield return null; yield return null;
            p.Shot("v2_15_walk_back_deck");
        }
    }
}