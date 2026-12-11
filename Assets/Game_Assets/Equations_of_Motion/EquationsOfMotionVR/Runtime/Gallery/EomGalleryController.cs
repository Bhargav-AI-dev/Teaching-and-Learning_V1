using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Level 3: one round per equation family. The learner selects the equation that directly finds the unknown.
    /// Correctness is decided from equation IDs and the problem's typed knowns. A wrong pick explains the missing variable,
    /// then that family gets new numbers and a new target order. All three families must pass.
    /// </summary>
    public sealed class EomGalleryController : MonoBehaviour
    {
        public static readonly EomProblemFamily[] Families = { EomProblemFamily.GalleryVelocity, EomProblemFamily.GalleryDisplacement, EomProblemFamily.GalleryNoTimeVelocity };

        public EomGameConfig config;
        public EomEquationTarget[] targets = new EomEquationTarget[3];
        public EomGalleryPresenter presenter;
        public EomPressButton nextButton;
        public EomPressButton hintButton;
        public EomVariantSelector selector;
        public EomRetryController retry;
        public EomInputRouter router;
        public EomProceduralAudio audioFx;

        public bool Active { get; private set; }
        public bool AwaitingNext { get; private set; }
        public int RoundIndex { get; private set; }
        public EomProblemVariant Current { get; private set; }
        public int[] Arrangement { get; private set; }
        public int WrongSelections { get; private set; }
        public event Action Completed;
        /// <summary>Every selection: the problem, the equation picked and whether it was right (raised before new numbers load).</summary>
        public event Action<EomProblemVariant, EomEquationId, bool> Picked;
        public event Action HintShown;
        readonly List<EomProblemFamily> solved = new List<EomProblemFamily>();
        int draws;
        int hintLevel;
        bool firstAttempt;
        bool wired;

        public bool CanAct { get { return Active && !AwaitingNext && (router == null || !router.Paused); } }
        public int SolvedCount { get { return solved.Count; } }
        public bool IsSolved(EomProblemFamily f) { return solved.Contains(f); }

        void Awake() { Wire(); }

        public void Wire()
        {
            if (wired) return;
            wired = true;
            foreach (var t in targets)
            {
                var tt = t;
                if (t != null && t.selectButton != null) t.selectButton.Pressed += b => Select(tt.Equation, tt);
            }
            if (nextButton != null) nextButton.Pressed += b => Next();
            if (hintButton != null) hintButton.Pressed += b => ShowHint();
        }

        public void Begin(bool first, IList<string> alreadySolved = null)
        {
            Wire();
            config.EnsureContent();
            firstAttempt = first;
            solved.Clear();
            if (alreadySolved != null) foreach (var f in Families) if (alreadySolved.Contains(f.ToString())) solved.Add(f);
            Active = true;
            AwaitingNext = false;
            Arrangement = null;
            if (nextButton != null) nextButton.gameObject.SetActive(false);
            LoadNextUnsolved();
        }

        public void Deactivate() { Active = false; }

        void LoadNextUnsolved()
        {
            RoundIndex = -1;
            for (int i = 0; i < Families.Length; i++) if (!solved.Contains(Families[i])) { RoundIndex = i; break; }
            if (RoundIndex < 0) { Finish(); return; }
            LoadRound(firstAttempt);
        }

        void LoadRound(bool canonical)
        {
            var fam = Families[RoundIndex];
            var def = config.Gallery(fam);
            string key = "gallery-" + fam;
            string id;
            if (canonical || selector == null) { id = def.variants[0].id; if (selector != null) selector.MarkUsed(key, id); }
            else if (def.ordered && Current != null && Current.family == fam) { id = def.NextAfter(Current.id); selector.MarkUsed(key, id); }
            else id = selector.Next(key, def.Ids());
            Current = def.Find(id);
            Arrangement = EomGalleryTargetLayout.Arrange(config.seed, draws++, Arrangement);
            for (int s = 0; s < targets.Length; s++) targets[s].Assign((EomEquationId)Arrangement[s]);
            hintLevel = 0;
            if (presenter != null)
            {
                presenter.SetProblem(Current.text + "\nConstant acceleration. Choose the equation that uses these values directly.");
                presenter.SetRound(solved.Count + 1, Families.Length);
                presenter.SetFeedback("Aim, then pull the trigger (or click) to select an equation.", new Color(0.95f, 0.96f, 1f));
            }
        }

        /// <summary>Selection by equation ID (from a shot, the SELECT button, or a key). Returns true when correct.</summary>
        public bool? Select(EomEquationId eq, EomEquationTarget source = null)
        {
            if (!CanAct || Current == null) return null;
            if (source != null) source.Flash();
            if (retry != null) retry.RecordAttempt(3);
            bool correct = EomEquationApplicability.IsDirect(eq, Current.knownMask, Current.unknown);
            if (Picked != null) Picked(Current, eq, correct);
            if (correct)
            {
                solved.Add(Families[RoundIndex]);
                AwaitingNext = true;
                if (presenter != null)
                {
                    presenter.SetFeedback("Correct: " + EomEquationApplicability.Explain(eq, Current.knownMask, Current.unknown) + "\n" + EomWorkedSolution.Substitution(Current), new Color(0.35f, 0.95f, 0.45f));
                    presenter.SetRound(solved.Count, Families.Length);
                }
                if (audioFx != null) audioFx.Play(EomSound.Success);
                if (nextButton != null) { nextButton.gameObject.SetActive(true); nextButton.SetLabel(solved.Count == Families.Length ? "FINISH" : "NEXT ROUND"); }
                return true;
            }
            WrongSelections++;
            if (retry != null) retry.RecordFailure(3, Current.id);
            string why = EomEquationApplicability.Explain(eq, Current.knownMask, Current.unknown);
            if (audioFx != null) audioFx.Play(EomSound.Error);
            LoadRound(false); // new equivalent numbers and a different target order
            if (presenter != null) presenter.SetFeedback(why + "\nNew numbers and a new target order \u2014 try again.", new Color(1f, 0.62f, 0.25f));
            return false;
        }

        public void Next()
        {
            if (!Active || !AwaitingNext) return;
            if (router != null && router.Paused) return;
            AwaitingNext = false;
            if (nextButton != null) nextButton.gameObject.SetActive(false);
            LoadNextUnsolved();
        }

        public string ShowHint()
        {
            if (!CanAct || Current == null) return null;
            string h = hintLevel < 3 ? EomHintController.ForProblem(Current, hintLevel == 0 ? 1 : (hintLevel == 1 ? 2 : 0)) : EomWorkedSolution.ExampleFor(Current.family);
            hintLevel = Mathf.Min(hintLevel + 1, 3);
            if (presenter != null) presenter.SetFeedback("Hint: " + h, new Color(0.95f, 0.96f, 1f));
            if (HintShown != null) HintShown();
            return h;
        }

        public List<string> SolvedFamilies() { var l = new List<string>(); foreach (var f in solved) l.Add(f.ToString()); return l; }

        public EomEquationTarget TargetFor(EomEquationId id) { foreach (var t in targets) if (t.Equation == id) return t; return null; }

        void Finish()
        {
            Active = false;
            AwaitingNext = false;
            if (audioFx != null) audioFx.Play(EomSound.Fanfare);
            if (Completed != null) Completed();
        }

        public EomLevelResult Result()
        {
            return new EomLevelResult
            {
                level = 3, success = true, title = "LEVEL 3 COMPLETE",
                concept = "The direct equation contains the unknown and only given quantities.",
                evidence = "Find v from u, a, t \u2192 v = u + at\nFind s from u, a, t \u2192 s = ut + \u00bdat\u00b2\nFind v without t \u2192 v\u00b2 = u\u00b2 + 2as" + (WrongSelections > 0 ? "\n(" + WrongSelections + " retries with new numbers)" : string.Empty)
            };
        }
    }
}