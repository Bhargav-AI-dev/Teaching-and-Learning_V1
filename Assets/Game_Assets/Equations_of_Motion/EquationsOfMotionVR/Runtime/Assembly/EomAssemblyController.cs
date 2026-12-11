using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Level 1: all three rows on the board at once. Rows are validated on CHECK ROW / CHECK ALL; verified rows lock green.
    /// Only three verified rows complete the level. A CHECK ALL with a wrong row gives feedback and a new setup at once:
    /// rows and blocks move, verified equations stay locked, and each wrong equation's hint moves with it.
    /// </summary>
    public sealed class EomAssemblyController : MonoBehaviour
    {
        public EomGameConfig config;
        public EomEquationRow[] rows = new EomEquationRow[3];
        public EomSymbolBlock[] blocks = new EomSymbolBlock[0];
        public EomAssemblyLayoutSpawner spawner;
        public EomBlockSnapController snap;
        public EomBlockRecovery recovery;
        public EomAssemblyPresenter presenter;
        public EomSymbolLegendPresenter legend;
        public EomPressButton checkAllButton;
        public EomPressButton newSetupButton;
        public EomPressButton hintButton;
        public EomPressButton legendButton;
        public EomRetryController retry;
        public EomVariantSelector selector;
        public EomInputRouter router;
        public EomProceduralAudio audioFx;

        public bool Active { get; private set; }
        public EomAssemblyLayout Layout { get; private set; }
        public int CheckAllFailures { get; private set; }
        public event Action Completed;
        /// <summary>A CHECK ALL, or the row check that completes the board: rows verified, complete, failed row checks since the last one.</summary>
        public event Action<int, bool, int> Checked;
        public event Action HintShown;
        /// <summary>Open the symbol card on every board (a planned scaffold), not only after a new setup.</summary>
        public bool alwaysShowLegend;
        int hintLevel;
        int rowFails;
        bool wired;

        public int VerifiedCount
        {
            get { int n = 0; foreach (var r in rows) if (r != null && r.Verified) n++; return n; }
        }

        void Awake() { Wire(); }

        public void Wire()
        {
            if (wired) return;
            wired = true;
            for (int i = 0; i < rows.Length; i++)
            {
                int r = i;
                if (rows[i] == null) continue;
                if (rows[i].checkButton != null) rows[i].checkButton.Pressed += b => CheckRow(r);
                if (rows[i].resetButton != null) rows[i].resetButton.Pressed += b => ResetRow(r);
            }
            if (checkAllButton != null) checkAllButton.Pressed += b => CheckAll();
            if (newSetupButton != null) newSetupButton.Pressed += b => TryNewSetup();
            if (hintButton != null) hintButton.Pressed += b => ShowHint();
            if (legendButton != null) legendButton.Pressed += b => { if (legend != null) legend.Toggle(); };
        }

        bool CanAct { get { return Active && (router == null || !router.Paused); } }

        public void Begin(EomAssemblyLayout layout)
        {
            Wire();
            Layout = layout;
            spawner.Apply(layout);
            foreach (var r in rows) { r.ShowCaption(false); r.SetStatus(string.Empty, Color.white); }
            hintLevel = 0;
            Active = true;
            if (router != null) router.BlocksEnabled = true;
            if (presenter != null)
            {
                presenter.SetProgress(0);
                presenter.SetFeedback(layout.layoutId == 0
                    ? "Grab the symbol blocks and build all three equations. Press CHECK on a row, or CHECK ALL."
                    : "New setup: same three equations, blocks and rows moved. The symbol card is open to help.", EomAssemblyPresenter.Neutral);
            }
            if (legend != null) legend.SetVisible(layout.showLegend || alwaysShowLegend);
            if (newSetupButton != null) newSetupButton.gameObject.SetActive(false);
        }

        public void Deactivate()
        {
            Active = false;
            if (snap != null) snap.CancelAllHolds();
            if (router != null) router.BlocksEnabled = false;
        }

        public EomRowCheck CheckRow(int r)
        {
            if (!CanAct || r < 0 || r >= rows.Length || rows[r].Verified) return null;
            var res = EomEquationTokenValidator.Validate(rows[r].Equation, rows[r].Tokens());
            if (res.Correct) Accept(r, res);
            else
            {
                rows[r].SetStatus(res.Message, EomAssemblyPresenter.Bad);
                if (audioFx != null) audioFx.Play(EomSound.Error);
                rowFails++;
            }
            if (res.Correct && VerifiedCount == rows.Length) { Report(true); Complete(); }
            return res;
        }

        void Accept(int r, EomRowCheck res)
        {
            rows[r].Lock(true);
            rows[r].ShowCaption(true);
            rows[r].SetStatus(res.Message, EomAssemblyPresenter.Good);
            if (presenter != null) presenter.SetProgress(VerifiedCount);
            if (audioFx != null) audioFx.Play(EomSound.Success);
        }

        /// <summary>
        /// Checks every row. Returns the number verified after the check. When a filled row is wrong the board changes at once
        /// (<see cref="NewSetupAfterFailure"/>); when the only problem is empty slots it stays, so unfinished work is kept.
        /// </summary>
        public int CheckAll()
        {
            if (!CanAct) return VerifiedCount;
            if (retry != null) retry.RecordAttempt(1);
            var hints = new Dictionary<EomEquationId, string>();
            bool anyWrong = false;
            for (int r = 0; r < rows.Length; r++)
            {
                if (rows[r].Verified) continue;
                var res = EomEquationTokenValidator.Validate(rows[r].Equation, rows[r].Tokens());
                if (res.Correct) Accept(r, res);
                else
                {
                    rows[r].SetStatus(res.Message, EomAssemblyPresenter.Bad);
                    hints[rows[r].Equation] = res.Message;
                    if (res.Verdict != EomRowVerdict.Incomplete) anyWrong = true;
                }
            }
            int v = VerifiedCount;
            Report(v == rows.Length);
            if (v == rows.Length) { Complete(); return v; }
            CheckAllFailures++;
            if (retry != null) retry.RecordFailure(1, "layout-" + (Layout != null ? Layout.layoutId : 0));
            if (audioFx != null) audioFx.Play(EomSound.Error);
            if (!anyWrong)
            {
                if (presenter != null) presenter.SetFeedback(v + "/3 correct. Fill every slot of the remaining rows, then check again.", EomAssemblyPresenter.Bad);
                return v;
            }
            NewSetupAfterFailure(hints);
            if (presenter != null) presenter.SetFeedback(v + "/3 correct. New setup: the rows and blocks have moved. Your verified equations stay; rebuild the others using the hints on their rows.", EomAssemblyPresenter.Bad);
            return v;
        }

        /// <summary>
        /// The board after a wrong CHECK ALL: a different layout (row order and tray cells change), the verified equations
        /// carried into their new rows exactly as built and locked, and each wrong equation's hint kept on its new row.
        /// </summary>
        void NewSetupAfterFailure(Dictionary<EomEquationId, string> hints)
        {
            var kept = new Dictionary<EomEquationId, List<EomTokenId?>>();
            foreach (var r in rows) if (r.Verified) kept[r.Equation] = r.Tokens();
            Begin(EomAssemblyLayout.Generate(NextLayoutId(), config != null ? config.seed : 9));
            foreach (var r in rows)
            {
                if (kept.TryGetValue(r.Equation, out var tokens)) Rebuild(r, tokens);
                else if (hints.TryGetValue(r.Equation, out var hint)) r.SetStatus(hint, EomAssemblyPresenter.Bad);
            }
            if (presenter != null) presenter.SetProgress(VerifiedCount);
        }

        /// <summary>Places a verified equation's blocks (taken from the tray) into a row and locks it green.</summary>
        void Rebuild(EomEquationRow row, List<EomTokenId?> tokens)
        {
            for (int i = 0; i < tokens.Count && i < row.ActiveCount; i++)
            {
                if (!tokens[i].HasValue) continue;
                foreach (var b in blocks)
                    if (b != null && b.token == tokens[i].Value && b.CurrentSocket == null && b.HeldBy < 0) { row.sockets[i].TryClaim(b); break; }
            }
            var res = EomEquationTokenValidator.Validate(row.Equation, row.Tokens());
            if (res.Correct) { row.Lock(true); row.ShowCaption(true); row.SetStatus(res.Message, EomAssemblyPresenter.Good); }
        }

        /// <summary>A different layout whose row order differs too (layout ids a multiple of 3 apart share a row order).</summary>
        int NextLayoutId()
        {
            int current = Layout != null ? Layout.layoutId : 0;
            for (int draw = 0; selector != null && draw < 3; draw++)
            {
                int id = selector.NextLayout(config != null ? config.layoutCount : 6);
                if (id != current && (id - current) % 3 != 0) return id;
            }
            return current + 1;
        }

        void Report(bool complete)
        {
            if (Checked != null) Checked(VerifiedCount, complete, rowFails);
            rowFails = 0;
        }

        public void ResetRow(int r)
        {
            if (!CanAct || r < 0 || r >= rows.Length) return;
            rows[r].ClearToHome();
            rows[r].ShowCaption(false);
            rows[r].SetStatus(string.Empty, Color.white);
            if (presenter != null) presenter.SetProgress(VerifiedCount);
        }

        /// <summary>Fresh board: different layout id (rows and tray cells change), all tokens back in the tray, progress reset.</summary>
        public void TryNewSetup()
        {
            if (!CanAct) return;
            Begin(EomAssemblyLayout.Generate(NextLayoutId(), config != null ? config.seed : 9));
        }

        public string ShowHint()
        {
            if (!CanAct) return null;
            EomEquationRow target = null;
            foreach (var r in rows) if (!r.Verified) { target = r; break; }
            if (target == null) return null;
            string h = "Hint (row " + (target.rowIndex + 1) + "): " + EomHintController.ForRow(target.Equation, hintLevel);
            hintLevel = Mathf.Min(hintLevel + 1, EomHintController.MaxLevel);
            if (presenter != null) presenter.SetFeedback(h, EomAssemblyPresenter.Neutral);
            if (HintShown != null) HintShown();
            return h;
        }

        void Complete()
        {
            Deactivate();
            if (presenter != null) { presenter.SetProgress(3); presenter.SetFeedback("All three equations assembled.", EomAssemblyPresenter.Good); }
            if (Completed != null) Completed();
        }

        public EomLevelResult Result()
        {
            return new EomLevelResult
            {
                level = 1, success = true, title = "LEVEL 1 COMPLETE",
                concept = "Three equations for straight-line motion with constant acceleration.",
                evidence = "v = u + at\ns = ut + \u00bdat\u00b2\nv\u00b2 = u\u00b2 + 2as\nAll 3 rows verified" + (CheckAllFailures > 0 ? " after " + (CheckAllFailures + 1) + " checks." : " on the first check.")
            };
        }
    }
}