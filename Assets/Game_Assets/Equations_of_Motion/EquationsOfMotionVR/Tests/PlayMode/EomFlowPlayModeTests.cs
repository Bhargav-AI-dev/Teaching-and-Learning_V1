using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    /// <summary>End-to-end checks on the real scene (persistence off, instant fades).</summary>
    public sealed class EomFlowPlayModeTests
    {
        EomScenePilot p;

        [UnitySetUp]
        public IEnumerator SetUp() { p = new EomScenePilot(); yield return EomScenePilot.Load(p); }

        IEnumerator Start()
        {
            Assert.AreEqual(EomGameState.Introduction, p.Flow.State);
            p.Press(p.Flow.instructions.primaryButton);
            yield return null;
            Assert.AreEqual(EomGameState.Assembly, p.Flow.State);
        }

        [UnityTest]
        public IEnumerator Assembly_OneOrTwoRowsDoNotUnlock_AllThreeDo()
        {
            yield return Start();
            var a = p.Flow.assembly;
            Assert.AreEqual(21, a.blocks.Count(b => b.AtHome), "all 21 tokens start in the tray");
            p.FillRow(p.RowFor(EomEquationId.VelocityTime), EomEquationDefinition.VelocityTime.Canonical);
            Assert.IsTrue(a.CheckRow(p.RowFor(EomEquationId.VelocityTime).rowIndex).Correct);
            Assert.AreEqual(EomGameState.Assembly, p.Flow.State, "one row is not enough");
            p.FillRow(p.RowFor(EomEquationId.DisplacementTime), EomEquationDefinition.DisplacementTime.Canonical);
            int layout = a.Layout.layoutId;
            a.CheckAll();
            Assert.AreEqual(2, a.VerifiedCount);
            Assert.AreEqual(EomGameState.Assembly, p.Flow.State, "two rows are not enough");
            Assert.AreEqual(layout, a.Layout.layoutId, "an unfilled row alone keeps the board");
            p.FillRow(p.RowFor(EomEquationId.VelocityDisplacement), EomEquationDefinition.VelocityDisplacement.Canonical);
            a.CheckAll();
            Assert.AreEqual(3, a.VerifiedCount);
            Assert.AreEqual(EomGameState.LevelComplete, p.Flow.State);
            Assert.IsTrue(p.Flow.levelResult.Visible);
        }

        [UnityTest]
        public IEnumerator Assembly_WrongRow_GetsHint_VerifiedRowLocks()
        {
            yield return Start();
            var row = p.RowFor(EomEquationId.DisplacementTime);
            var wrong = new[] { EomTokenId.S, EomTokenId.Equals, EomTokenId.U, EomTokenId.T, EomTokenId.Plus, EomTokenId.Half, EomTokenId.A, EomTokenId.T };
            p.FillRow(row, wrong);
            var r = p.Flow.assembly.CheckRow(row.rowIndex);
            Assert.IsFalse(r.Correct);
            StringAssert.Contains("t\u00b2", row.status.text);
            Assert.AreEqual(EomTokenId.T, row.sockets[7].Token, "no automatic placement");
            var r1 = p.RowFor(EomEquationId.VelocityDisplacement);
            p.FillRow(r1, EomEquationDefinition.VelocityDisplacement.Canonical);
            Assert.IsTrue(p.Flow.assembly.CheckRow(r1.rowIndex).Correct);
            Assert.IsTrue(r1.caption.gameObject.activeSelf, "caption revealed only after success");
            var locked = r1.sockets[0].Occupant;
            Assert.IsFalse(p.Snap.Grab(locked, 1), "verified rows lock against grabs");
            p.Flow.assembly.ResetRow(r1.rowIndex);
            Assert.IsFalse(r1.Locked);
        }

        [UnityTest]
        public IEnumerator Assembly_WrongCheckAll_GivesNewSetup_KeepsVerifiedRows_AndHints()
        {
            yield return Start();
            var a = p.Flow.assembly;
            int before = a.Layout.layoutId;
            p.FillRow(p.RowFor(EomEquationId.VelocityTime), EomEquationDefinition.VelocityTime.Canonical);
            var wrong = new[] { EomTokenId.S, EomTokenId.Equals, EomTokenId.U, EomTokenId.T, EomTokenId.Plus, EomTokenId.Half, EomTokenId.A, EomTokenId.T };
            p.FillRow(p.RowFor(EomEquationId.DisplacementTime), wrong);
            int rowBefore = p.RowFor(EomEquationId.VelocityTime).rowIndex;
            Assert.AreEqual(1, a.CheckAll());
            Assert.AreNotEqual(before, a.Layout.layoutId, "a wrong row brings a new setup at once");
            Assert.AreNotEqual(rowBefore, p.RowFor(EomEquationId.VelocityTime).rowIndex, "the rows moved");
            Assert.AreEqual(1, a.VerifiedCount, "the verified equation is kept");
            Assert.IsTrue(p.RowFor(EomEquationId.VelocityTime).Locked);
            StringAssert.Contains("t²", p.RowFor(EomEquationId.DisplacementTime).status.text, "the wrong equation's hint moved with it");
            Assert.AreEqual(0, p.RowFor(EomEquationId.DisplacementTime).FilledCount(), "the wrong row starts empty");
            Assert.AreEqual(21 - EomEquationDefinition.VelocityTime.SlotCount, a.blocks.Count(b => b.AtHome), "every other block is back in the tray");
            Assert.IsFalse(a.newSetupButton.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Assembly_TryNewSetup_ChangesLayout_AndReturnsAllTokens()
        {
            yield return Start();
            int before = p.Flow.assembly.Layout.layoutId;
            p.FillRow(p.RowFor(EomEquationId.VelocityTime), EomEquationDefinition.VelocityTime.Canonical);
            p.Flow.assembly.CheckAll();
            p.Flow.assembly.TryNewSetup();
            Assert.AreNotEqual(before, p.Flow.assembly.Layout.layoutId);
            Assert.AreEqual(0, p.Flow.assembly.VerifiedCount);
            Assert.AreEqual(21, p.Flow.assembly.blocks.Count(b => b.AtHome));
        }

        IEnumerator ToEscape()
        {
            yield return Start();
            p.CompleteAssembly();
            p.Press(p.Flow.levelResult.continueButton);
            yield return null;
            Assert.AreEqual(EomGameState.EscapeTasks, p.Flow.State);
        }

        [UnityTest]
        public IEnumerator Escape_InvalidInput_CostsNoAttempt_DoubleSubmitCountsOnce_HatchAt3()
        {
            yield return ToEscape();
            var e = p.Flow.escape;
            Assert.AreEqual(string.Empty, e.cards[0].Entry.Text, "inputs start blank");
            Assert.AreEqual("LOCKED", e.hatch.statusTitle.text);
            Assert.AreEqual("0/3 SOLVED", e.hatch.statusDetail.text);
            Assert.AreEqual(EomSubmitOutcome.Invalid, e.Submit(0));
            Assert.AreEqual(0, e.cards[0].Attempts);
            p.Type(0, 10);
            Assert.AreEqual(EomSubmitOutcome.Correct, e.Submit(0));
            Assert.AreEqual(EomSubmitOutcome.Ignored, e.Submit(0));
            Assert.AreEqual(1, e.SolvedCount);
            Assert.IsFalse(e.hatch.IsUnlocked, "hatch stays locked before 3/3");
            p.Type(1, 60); e.Submit(1);
            Assert.IsFalse(e.hatch.IsUnlocked);
            p.Type(2, 0); e.Submit(2);
            Assert.IsTrue(e.hatch.IsUnlocked);
            Assert.AreEqual(EomGameState.HatchUnlocked, p.Flow.State);
        }

        [UnityTest]
        public IEnumerator Escape_WrongAnswer_ReplacesOnlyThatCard()
        {
            yield return ToEscape();
            var e = p.Flow.escape;
            p.Type(0, 10); e.Submit(0);
            string other = e.cards[2].Variant.id;
            string before = e.cards[1].Variant.id;
            p.Type(1, 59); 
            Assert.AreEqual(EomSubmitOutcome.Incorrect, e.Submit(1));
            Assert.AreNotEqual(before, e.cards[1].Variant.id, "new numbers on the failed card");
            Assert.AreEqual(other, e.cards[2].Variant.id, "other cards keep their numbers");
            Assert.IsTrue(e.cards[0].Solved, "solved card stays solved");
        }

        [UnityTest]
        public IEnumerator Pause_BlocksScoredActions()
        {
            yield return ToEscape();
            p.Type(0, 10);
            p.Router.SetPaused(true);
            Assert.AreEqual(EomSubmitOutcome.Ignored, p.Flow.escape.Submit(0));
            Assert.IsFalse(p.Flow.escape.cards[0].submitButton.TryPress(2, true), "card buttons are disabled while paused");
            Assert.IsTrue(p.Flow.pause.resumeButton.TryPress(2, true), "pause menu buttons still work");
            Assert.IsFalse(p.Router.Paused);
            Assert.AreEqual(EomSubmitOutcome.Correct, p.Flow.escape.Submit(0));
        }

        IEnumerator ToGallery()
        {
            yield return ToEscape();
            p.SolveEscape();
            p.Press(p.Flow.levelResult.continueButton);
            yield return null;
            Assert.AreEqual(EomGameState.Gallery, p.Flow.State);
            yield return null;
        }

        Ray RayTo(Vector3 target)
        {
            var o = new Vector3(0.3f, 1.5f, 19.2f);
            return new Ray(o, (target - o).normalized);
        }

        [UnityTest]
        public IEnumerator Gallery_OcclusionBlocks_NoHitIsNeutral()
        {
            yield return ToGallery();
            var g = p.Flow.gallery;
            var t = g.targets[1];
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = Vector3.Lerp(new Vector3(0.3f, 1.5f, 19.2f), t.AimPoint, 0.5f);
            wall.transform.localScale = new Vector3(3f, 3f, 0.2f);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(EomShotResult.Blocked, p.Blaster.Fire(RayTo(t.AimPoint)));
            Assert.AreEqual(0, g.SolvedCount); Assert.AreEqual(0, g.WrongSelections);
            Object.Destroy(wall);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(EomShotResult.NoHit, p.Blaster.Fire(new Ray(new Vector3(0, 1.5f, 19.2f), Vector3.up)));
            Assert.AreEqual(0, g.WrongSelections, "a miss is practice, not a wrong equation");
        }

        [UnityTest]
        public IEnumerator Gallery_CorrectnessFollowsIds_WrongChangesProblemAndOrder_AllFamiliesRequired()
        {
            yield return ToGallery();
            var g = p.Flow.gallery;
            // wrong pick first
            var cur = g.Current;
            var wrongId = EomEquationDefinition.All.First(d => !EomEquationApplicability.IsDirect(d.Id, cur.knownMask, cur.unknown)).Id;
            var arrangement = (int[])g.Arrangement.Clone();
            Assert.AreEqual(EomShotResult.Target, p.Blaster.Fire(RayTo(g.TargetFor(wrongId).AimPoint)));
            Assert.AreNotEqual(cur.id, g.Current.id, "new numbers after a wrong pick");
            Assert.IsFalse(EomGalleryTargetLayout.Same(arrangement, g.Arrangement), "new target order");
            for (int round = 0; round < 3; round++)
            {
                yield return new WaitForSeconds(0.3f);
                var c = g.Current;
                var right = EomEquationApplicability.DirectEquations(c.knownMask, c.unknown)[0];
                Assert.AreEqual(EomShotResult.Target, p.Blaster.Fire(RayTo(g.TargetFor(right).AimPoint)));
                Assert.AreEqual(round + 1, g.SolvedCount);
                if (round < 2) Assert.AreEqual(EomGameState.Gallery, p.Flow.State, "all three families are required");
                p.Press(g.nextButton);
                yield return null;
            }
            Assert.AreEqual(EomGameState.LevelComplete, p.Flow.State);
        }

        [UnityTest]
        public IEnumerator DesktopAndXrPointers_PressTheSameButton()
        {
            yield return Start();
            var btn = p.Flow.assembly.hintButton;
            var target = btn.transform.position;
            var o = target + new Vector3(0f, 0.3f, -0.6f);
            var dir = (target - o).normalized;
            Object.FindAnyObjectByType<EomXRInputBridge>().enabled = false;      // the test plays the bridges' role
            Object.FindAnyObjectByType<EomDesktopInputBridge>().enabled = false;
            int before = btn.PressCount;
            p.Router.SetPointer(1, new EomPointerState { Active = true, Origin = o, Direction = dir, GripPosition = o, Trigger = true, TriggerDown = true });
            p.Router.SetPointer(2, new EomPointerState { Active = false, IsMouse = true });
            yield return null;
            Assert.AreEqual(before + 1, btn.PressCount, "XR ray + trigger");
            p.Router.SetPointer(1, new EomPointerState { Active = false });
            p.Router.SetPointer(2, new EomPointerState { Active = true, IsMouse = true, Origin = o, Direction = dir, Trigger = true, TriggerDown = true });
            yield return null;
            Assert.AreEqual(before + 2, btn.PressCount, "mouse click");
        }

        IEnumerator Assess(int correct)
        {
            Assert.IsTrue(p.Flow.Progress != null);
            p.Flow.EnterAssessment();
            yield return null;
            var a = p.Flow.assessment;
            Assert.AreEqual(EomGameState.FinalAssessment, p.Flow.State);
            Assert.AreEqual(3, a.Questions.Count);
            for (int i = 0; i < 3; i++)
            {
                var q = a.Questions[i];
                int right = System.Array.IndexOf(a.DisplayOrder, q.correctIndex);
                a.Choose(i < correct ? right : (right + 1) % q.choices.Length);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Final_ThreeCorrect_OpensExit_MissingNextSceneIsSafe()
        {
            yield return Assess(3);
            Assert.AreEqual(EomGameState.TopicComplete, p.Flow.State);
            Assert.IsTrue(p.Flow.finalExit.IsUnlocked);
            p.Flow.gateway.nextTopicSceneName = "NoSuchScene_ForTest";
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("not in the build"));
            p.Press(p.Flow.assessment.presenter.continueButton);
            yield return null;
            Assert.AreEqual(1, p.Flow.gateway.Invocations);
            Assert.IsFalse(p.Flow.gateway.LastInvocationLoadedScene);
            Assert.AreEqual("TOPIC COMPLETE", p.Flow.instructions.heading.text);
        }

        [UnityTest]
        public IEnumerator Final_TwoCorrect_RestartsLevel2()
        {
            yield return Assess(2);
            Assert.AreEqual(EomGameState.Remediation, p.Flow.State);
            Assert.IsFalse(p.Flow.finalExit.IsUnlocked);
            p.Press(p.Flow.assessment.presenter.continueButton);
            yield return null;
            Assert.AreEqual(EomGameState.EscapeTasks, p.Flow.State);
            Assert.AreEqual(0, p.Flow.escape.SolvedCount, "Level 2 is reset");
            Assert.AreEqual(0, p.Flow.Progress.gallerySolved.Count, "Level 3 is reset");
        }

        [UnityTest]
        public IEnumerator Final_OneCorrect_RestartsLevel1_WithNewLayout()
        {
            yield return Assess(1);
            p.Press(p.Flow.assessment.presenter.continueButton);
            yield return null;
            Assert.AreEqual(EomGameState.Assembly, p.Flow.State);
            Assert.AreNotEqual(0, p.Flow.assembly.Layout.layoutId);
        }
    }
}