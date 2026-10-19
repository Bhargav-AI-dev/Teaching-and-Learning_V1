using System;
using System.Text;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Level 1: all three rows on the board at once. Rows are validated on CHECK ROW / CHECK ALL; verified rows lock green.
    /// Only three verified rows complete the level. A failed CHECK ALL gives feedback first and offers TRY NEW SETUP.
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
        int hintLevel;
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
            if (legend != null) legend.SetVisible(layout.showLegend);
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
            }
            if (res.Correct && VerifiedCount == rows.Length) Complete();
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

        /// <summary>Checks every row. Returns the number verified after the check.</summary>
        public int CheckAll()
        {
            if (!CanAct) return VerifiedCount;
            if (retry != null) retry.RecordAttempt(1);
            var summary = new StringBuilder();
            for (int r = 0; r < rows.Length; r++)
            {
                if (rows[r].Verified) continue;
                var res = EomEquationTokenValidator.Validate(rows[r].Equation, rows[r].Tokens());
                if (res.Correct) Accept(r, res);
                else
                {
                    rows[r].SetStatus(res.Message, EomAssemblyPresenter.Bad);
                    summary.Append("Row ").Append(r + 1).Append(": ").Append(res.Message).Append('\n');
                }
            }
            int v = VerifiedCount;
            if (v == rows.Length) { Complete(); return v; }
            CheckAllFailures++;
            if (retry != null) retry.RecordFailure(1, "layout-" + (Layout != null ? Layout.layoutId : 0));
            if (presenter != null) presenter.SetFeedback(v + "/3 correct. Revise this attempt using the hints, or press TRY NEW SETUP for a fresh board.", EomAssemblyPresenter.Bad);
            if (newSetupButton != null) newSetupButton.gameObject.SetActive(true);
            if (audioFx != null) audioFx.Play(EomSound.Error);
            return v;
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
            int id = selector != null ? selector.NextLayout(config != null ? config.layoutCount : 6) : (Layout != null ? Layout.layoutId + 1 : 1);
            if (Layout != null && id == Layout.layoutId) id = Layout.layoutId + 1;
            Begin(EomAssemblyLayout.Generate(id, config != null ? config.seed : 9));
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