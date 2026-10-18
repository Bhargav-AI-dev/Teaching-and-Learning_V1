using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.Tests
{
    /// <summary>Chance counting, the ten-second rescue timer, the rescue questions, mission picking, the state machine and the movement rules.</summary>
    public sealed class ArFlowLogicTests
    {
        // ------------------------------------------------------------------ chances
        [Test]
        public void Chances_TwoPerLevel_FirstFailureLeavesOne_SecondIsFinal()
        {
            var c = new ArChanceTracker();
            Assert.AreEqual(2, c.ChancesLeft); Assert.AreEqual(1, c.CurrentChanceNumber); Assert.IsFalse(c.IsLastChance);
            Assert.AreEqual(ArChanceTracker.FailureResult.RetryAvailable, c.RegisterFailure());
            Assert.AreEqual(1, c.ChancesLeft); Assert.AreEqual(2, c.CurrentChanceNumber); Assert.IsTrue(c.IsLastChance);
            Assert.AreEqual(ArChanceTracker.FailureResult.FinalFailure, c.RegisterFailure());
            Assert.AreEqual(0, c.ChancesLeft);
        }

        [Test]
        public void Chances_ARescueUsesNoChance()
        {
            var c = new ArChanceTracker();
            c.RegisterRescue(); c.RegisterRescue();
            Assert.AreEqual(2, c.ChancesLeft); Assert.AreEqual(2, c.Rescues);
        }

        [Test]
        public void Chances_CompletingLevelsAdvancesAndResetsChances_Level3MarksTheTopicComplete()
        {
            var c = new ArChanceTracker();
            c.RegisterFailure();
            c.CompleteLevel();
            Assert.AreEqual(2, c.Level); Assert.AreEqual(2, c.ChancesLeft, "fresh chances in the next level");
            c.CompleteLevel();
            Assert.AreEqual(3, c.Level); Assert.IsFalse(c.TopicComplete);
            c.CompleteLevel();
            Assert.IsTrue(c.TopicComplete);
        }

        [Test]
        public void Chances_FinalFailureBlastsAndReturnsToLevelOneWithFreshChances()
        {
            var c = new ArChanceTracker();
            c.CompleteLevel(); c.CompleteLevel();
            Assert.AreEqual(3, c.Level);
            c.RegisterFailure();
            Assert.AreEqual(ArChanceTracker.FailureResult.FinalFailure, c.RegisterFailure());
            c.BlastAndReturnToLevelOne();
            Assert.AreEqual(1, c.Level); Assert.AreEqual(2, c.ChancesLeft); Assert.AreEqual(1, c.RocketsLost); Assert.IsFalse(c.TopicComplete);
        }

        // ------------------------------------------------------------------ rescue timer and questions
        static ArRescueQuestion Q() { return ArRescueQuestionBank.Build(200, 10, 0, new System.Random(1)); }

        [Test]
        public void RescueTimer_IsTenSeconds_CountsDown_AndExpires()
        {
            var t = new ArRescueTimer();
            t.Start(Q());
            Assert.AreEqual(10.0, t.Duration, 0.0); Assert.AreEqual(10, t.DisplaySeconds);
            Assert.IsFalse(t.Tick(4.0)); Assert.AreEqual(6.0, t.Remaining, 1e-9); Assert.AreEqual(6, t.DisplaySeconds);
            Assert.IsFalse(t.Tick(5.9)); Assert.IsTrue(t.IsRunning); Assert.AreEqual(1, t.DisplaySeconds);
            Assert.IsTrue(t.Tick(0.2), "expires exactly once");
            Assert.AreEqual(ArRescueTimer.State.Expired, t.Current); Assert.AreEqual(0, t.DisplaySeconds);
            Assert.IsFalse(t.Tick(1.0));
            Assert.IsFalse(t.Answer(t.Question.CorrectIndex), "too late");
        }

        [Test]
        public void RescueTimer_ACorrectAnswerWithinTheTimeSaves_AWrongOneEndsTheRescue()
        {
            var t = new ArRescueTimer();
            t.Start(Q());
            t.Tick(9.9);
            Assert.IsTrue(t.Answer(t.Question.CorrectIndex));
            Assert.AreEqual(ArRescueTimer.State.Saved, t.Current);
            t.Start(Q());
            int wrong = (t.Question.CorrectIndex + 1) % 3;
            Assert.IsFalse(t.Answer(wrong));
            Assert.AreEqual(ArRescueTimer.State.WrongAnswer, t.Current);
        }

        [Test]
        public void RescueQuestions_AreSimpleMetresPerSecondQuestions_WithThreeDistinctOptions_AndAValidCorrectAnswer()
        {
            for (int seed = 1; seed <= 300; seed++)
            {
                var q = ArRescueQuestionBank.Create(seed);
                Assert.AreEqual(3, q.Options.Length);
                Assert.AreNotEqual(q.Options[0], q.Options[1]); Assert.AreNotEqual(q.Options[1], q.Options[2]); Assert.AreNotEqual(q.Options[0], q.Options[2]);
                Assert.That(q.CorrectIndex, Is.InRange(0, 2));
                StringAssert.Contains("m", q.Prompt);
            }
            var a = ArRescueQuestionBank.Create(5); var b = ArRescueQuestionBank.Create(5);
            Assert.AreEqual(a.Prompt, b.Prompt); Assert.AreEqual(a.CorrectIndex, b.CorrectIndex);
        }

        [Test]
        public void RescueQuestion_TheSpeedQuestionIsDistanceOverTime_AsInTheBrief()
        {
            var q = ArRescueQuestionBank.Build(200, 10, 0, new System.Random(3));
            StringAssert.Contains("200 m in 10 s", q.Prompt);
            Assert.AreEqual("20 m/s", q.CorrectText);
        }

        // ------------------------------------------------------------------ mission picker
        [Test]
        public void MissionPicker_NeverRepeatsInARow_AndUsesEveryMissionBeforeRepeating()
        {
            using (var data = new ArTestData())
            {
                var picker = new ArMissionPicker(11);
                var seen = new HashSet<string>();
                string last = null;
                for (int i = 0; i < data.L1.variants.Count; i++)
                {
                    var v = picker.Next(data.L1);
                    Assert.AreNotEqual(last, v.variantId);
                    Assert.IsTrue(seen.Add(v.variantId), "each used once per cycle");
                    last = v.variantId;
                }
                var again = picker.Next(data.L1);
                Assert.AreNotEqual(last, again.variantId);
            }
        }

        // ------------------------------------------------------------------ state machine
        [Test]
        public void StateMachine_FollowsTheFreePlayFlow()
        {
            var ok = new[]
            {
                new[] { ArMissionPhase.Boot, ArMissionPhase.Card }, new[] { ArMissionPhase.Card, ArMissionPhase.Flying },
                new[] { ArMissionPhase.Flying, ArMissionPhase.Hover }, new[] { ArMissionPhase.Hover, ArMissionPhase.Flying },
                new[] { ArMissionPhase.Flying, ArMissionPhase.Alert }, new[] { ArMissionPhase.Alert, ArMissionPhase.Flying },
                new[] { ArMissionPhase.Alert, ArMissionPhase.Evaluation }, new[] { ArMissionPhase.Flying, ArMissionPhase.Evaluation },
                new[] { ArMissionPhase.Evaluation, ArMissionPhase.Success }, new[] { ArMissionPhase.Evaluation, ArMissionPhase.Rescue },
                new[] { ArMissionPhase.Evaluation, ArMissionPhase.Blast }, new[] { ArMissionPhase.Rescue, ArMissionPhase.Blast },
                new[] { ArMissionPhase.Rescue, ArMissionPhase.Failed }, new[] { ArMissionPhase.Rescue, ArMissionPhase.Card },
                new[] { ArMissionPhase.Blast, ArMissionPhase.Card }, new[] { ArMissionPhase.Failed, ArMissionPhase.Card },
                new[] { ArMissionPhase.Success, ArMissionPhase.Card }, new[] { ArMissionPhase.Success, ArMissionPhase.TopicComplete },
                new[] { ArMissionPhase.TopicComplete, ArMissionPhase.Card }
            };
            foreach (var p in ok) Assert.IsTrue(ArRocketGameStateMachine.IsAllowed(p[0], p[1]), p[0] + " -> " + p[1]);
            var bad = new[]
            {
                new[] { ArMissionPhase.Card, ArMissionPhase.Success }, new[] { ArMissionPhase.Card, ArMissionPhase.Blast },
                new[] { ArMissionPhase.Success, ArMissionPhase.Blast }, new[] { ArMissionPhase.Blast, ArMissionPhase.Flying },
                new[] { ArMissionPhase.Boot, ArMissionPhase.Flying }, new[] { ArMissionPhase.Failed, ArMissionPhase.Blast }
            };
            foreach (var p in bad) Assert.IsFalse(ArRocketGameStateMachine.IsAllowed(p[0], p[1]), p[0] + " -> " + p[1]);
            Assert.IsFalse(ArRocketGameStateMachine.IsAllowed(ArMissionPhase.Card, ArMissionPhase.Card));
        }

        [Test]
        public void StateMachine_ABlastReturnsToACard()
        {
            var go = new GameObject("sm");
            try
            {
                var sm = go.AddComponent<ArRocketGameStateMachine>();
                Assert.IsTrue(sm.TryEnter(ArMissionPhase.Card)); Assert.IsTrue(sm.TryEnter(ArMissionPhase.Flying));
                Assert.IsTrue(sm.TryEnter(ArMissionPhase.Evaluation)); Assert.IsTrue(sm.TryEnter(ArMissionPhase.Blast));
                Assert.IsTrue(sm.TryEnter(ArMissionPhase.Card));
                Assert.AreEqual(ArMissionPhase.Card, sm.Phase);
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ------------------------------------------------------------------ dial and movement rules
        [Test]
        public void Dial_StepsInTensAndStaysInRange()
        {
            var go = new GameObject("dial");
            try
            {
                var d = go.AddComponent<ArVelocityDial>();
                d.Configure(10, 100, 10, 10);
                Assert.AreEqual(10, d.Value);
                Assert.IsFalse(d.Nudge(-1), "cannot go below the minimum");
                Assert.IsTrue(d.Nudge(1)); Assert.AreEqual(20, d.Value);
                for (int i = 0; i < 20; i++) d.Nudge(1);
                Assert.AreEqual(100, d.Value); Assert.IsFalse(d.Nudge(1));
                d.SetValue(47); Assert.AreEqual(50, d.Value % 10 == 0 ? 50 : -1, "values snap to multiples of ten");
                Assert.AreEqual(0, d.Value % 10);
                d.Configure(10, 70, 10, 10);
                d.SetValue(100); Assert.AreEqual(70, d.Value, "the Level 2 dial maximum follows the mission");
                d.SetInteractable(false); Assert.IsFalse(d.Nudge(-1));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Locomotion_ClampsToTheDeck_AndTheReachZoneNeedsYouAtTheConsole()
        {
            var inside = ArPlayerLocomotion.ClampToRect(new Vector3(9f, 1.7f, 3f), -5.4f, 5.4f, -4f, 0.12f);
            Assert.AreEqual(5.4f, inside.x, 1e-6f); Assert.AreEqual(0.12f, inside.z, 1e-6f); Assert.AreEqual(1.7f, inside.y, 1e-6f);
            var ok = ArPlayerLocomotion.ClampToRect(new Vector3(1f, 1.7f, -1f), -5.4f, 5.4f, -4f, 0.12f);
            Assert.AreEqual(new Vector3(1f, 1.7f, -1f), ok);
            Assert.IsTrue(ArPlayerLocomotion.IsInReach(new Vector3(0f, 1.7f, 0f), 1.9f, -0.85f));
            Assert.IsFalse(ArPlayerLocomotion.IsInReach(new Vector3(-3.6f, 1.7f, -0.6f), 1.9f, -0.85f), "left deck is out of reach");
            Assert.IsFalse(ArPlayerLocomotion.IsInReach(new Vector3(0f, 1.7f, -2.8f), 1.9f, -0.85f), "back deck is out of reach");
        }

        [Test]
        public void Accessibility_MovementModeSelectsSmoothTeleportOrBoth()
        {
            var s = ScriptableObject.CreateInstance<ArAccessibilitySettings>();
            try
            {
                Assert.IsTrue(s.SmoothWalkingAllowed && s.TeleportAllowed, "default: both");
                s.locomotion = ArLocomotionMode.Smooth; Assert.IsTrue(s.SmoothWalkingAllowed); Assert.IsFalse(s.TeleportAllowed);
                s.locomotion = ArLocomotionMode.Teleport; Assert.IsFalse(s.SmoothWalkingAllowed); Assert.IsTrue(s.TeleportAllowed);
                var c = s.Clone(); Assert.AreEqual(ArLocomotionMode.Teleport, c.locomotion);
                Object.DestroyImmediate(c);
            }
            finally { Object.DestroyImmediate(s); }
        }
    }
}