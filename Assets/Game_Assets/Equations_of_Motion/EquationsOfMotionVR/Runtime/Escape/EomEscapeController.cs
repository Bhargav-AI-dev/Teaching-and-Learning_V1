using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Level 2: three blank-input cards, a shared Known/Unknown/Equation workbench and keypad. Invalid input never costs an
    /// attempt, solved cards never count twice, a wrong answer replaces only that card's numbers, and the hatch opens at 3/3.
    /// </summary>
    /// <summary>One scored escape-room answer, for the session log.</summary>
    public sealed class EomEscapeSubmission
    {
        public EomProblemVariant variant;
        public double value, expected;
        public bool correct;
        /// <summary>The equation chosen on the workbench for the card (EomEquationId), -1 for none.</summary>
        public int equation = -1;
        public string reason = "";
    }

    public sealed class EomEscapeController : MonoBehaviour
    {
        public EomGameConfig config;
        public EomProblemCard[] cards = new EomProblemCard[3];
        public EomKnownUnknownSelector workbench;
        public EomNumericKeypad keypad;
        public EomHatchController hatch;
        public EomProblemPresenter presenter;
        public EomPressButton hintButton;
        public EomVariantSelector selector;
        public EomRetryController retry;
        public EomInputRouter router;
        public EomProceduralAudio audioFx;

        public bool Active { get; private set; }
        public int ActiveCard { get; private set; }
        public event Action Completed;
        public event Action<string> TaskSolved;
        /// <summary>Every scored submission (not invalid input), raised before a wrong card gets new numbers.</summary>
        public event Action<EomEscapeSubmission> Submitted;
        public event Action HintShown;
        public event Action Edited;
        readonly List<string> solvedFamilies = new List<string>();
        readonly int[] hintLevels = new int[3];
        bool wired;

        public int SolvedCount { get { return solvedFamilies.Count; } }
        public bool CanAct { get { return Active && (router == null || !router.Paused); } }
        public EomProblemVariant ActiveVariant { get { return ActiveCard >= 0 && ActiveCard < cards.Length ? cards[ActiveCard].Variant : null; } }

        static readonly Color Good = new Color(0.35f, 0.95f, 0.45f);
        static readonly Color Bad = new Color(1f, 0.62f, 0.25f);
        static readonly Color Neutral = new Color(0.95f, 0.96f, 1f);

        void Awake() { Wire(); }

        public void Wire()
        {
            if (wired) return;
            wired = true;
            for (int i = 0; i < cards.Length; i++)
            {
                int c = i;
                if (cards[i] == null) continue;
                if (cards[i].selectButton != null) cards[i].selectButton.Pressed += b => SelectCard(c);
                if (cards[i].submitButton != null) cards[i].submitButton.Pressed += b => Submit(c);
            }
            if (hintButton != null) hintButton.Pressed += b => ShowHint();
            if (keypad != null) { keypad.escape = this; keypad.Wire(); }
            if (workbench != null) { workbench.escape = this; workbench.Wire(); }
        }

        string PickVariant(EomProblemDefinition def, bool firstAttempt)
        {
            string key = "escape-" + def.family;
            if (firstAttempt || selector == null) { if (selector != null) selector.MarkUsed(key, def.variants[0].id); return def.variants[0].id; }
            return selector.Next(key, def.Ids());
        }

        /// <summary>Starts the station. firstAttempt uses the canonical problems; replays draw unseen equivalents. Already-solved IDs stay solved.</summary>
        public void Begin(bool firstAttempt, IList<string> alreadySolved = null)
        {
            Wire();
            config.EnsureContent();
            solvedFamilies.Clear();
            for (int i = 0; i < cards.Length; i++)
            {
                var def = config.escapeProblems[i];
                cards[i].index = i;
                cards[i].Show(def, def.Find(PickVariant(def, firstAttempt)));
                cards[i].Attempts = 0;
                hintLevels[i] = 0;
                if (alreadySolved != null && alreadySolved.Contains(def.family.ToString()))
                {
                    solvedFamilies.Add(def.family.ToString());
                    cards[i].MarkSolved("Solved earlier.");
                }
            }
            if (workbench != null) workbench.ResetAll();
            if (hatch != null) { hatch.Lock(); hatch.SetProgress(SolvedCount, cards.Length); }
            Active = true;
            int first = 0;
            while (first < cards.Length - 1 && cards[first].Solved) first++;
            SelectCard(first);
            if (presenter != null) presenter.SetFeedback("Pick a card, mark the knowns and the unknown, choose the equation, then type the answer on the keypad and press SUBMIT.", Neutral);
            if (SolvedCount == cards.Length) Finish();
        }

        public void Deactivate() { Active = false; }

        public void SelectCard(int i)
        {
            if (!Active || i < 0 || i >= cards.Length) return;
            ActiveCard = i;
            for (int k = 0; k < cards.Length; k++) cards[k].SetHighlighted(k == i);
            if (workbench != null) workbench.ShowCard(i);
            if (presenter != null) presenter.SetActiveCard(i);
        }

        /// <summary>Keypad / keyboard entry for the active card (both input modes call this).</summary>
        public void Command(EomCommand c, int arg)
        {
            if (!CanAct || ActiveCard < 0) return;
            var card = cards[ActiveCard];
            if (card.Solved && c != EomCommand.Submit) return;
            switch (c)
            {
                case EomCommand.Digit: card.Entry.Digit(arg); break;
                case EomCommand.Minus: card.Entry.ToggleSign(); break;
                case EomCommand.Decimal: card.Entry.Decimal(); break;
                case EomCommand.Backspace: card.Entry.Backspace(); break;
                case EomCommand.Clear: card.Entry.Clear(); break;
                case EomCommand.Submit: Submit(ActiveCard); return;
                default: return;
            }
            card.RefreshEntry();
            if (Edited != null) Edited();
        }

        public void ShowWorkbenchFeedback(string text, bool good)
        {
            if (presenter != null) presenter.SetFeedback(text, good ? Good : Bad);
        }

        public EomSubmitOutcome Submit(int i)
        {
            if (!CanAct || i < 0 || i >= cards.Length) return EomSubmitOutcome.Ignored;
            var card = cards[i];
            if (card.Solved) return EomSubmitOutcome.Ignored;
            if (i != ActiveCard) SelectCard(i);
            double value; string error;
            if (!EomAnswerEvaluator.TryParse(card.Entry.Text, out value, out error))
            {
                card.SetFeedback(error, Bad);
                return EomSubmitOutcome.Invalid;
            }
            var v = card.Variant;
            double expected = EomKinematicsMath.Solve(v);
            card.Attempts++;
            if (retry != null) retry.RecordAttempt(2);
            int chosen = workbench != null ? workbench.Equation(card.index) : -1;
            bool right = EomAnswerEvaluator.IsCorrect(value, expected, config.absoluteTolerance, config.relativeTolerance);
            if (Submitted != null)
                Submitted(new EomEscapeSubmission { variant = v, value = value, expected = expected, correct = right, equation = chosen,
                    reason = right ? "" : Reason(v, value, chosen, config.absoluteTolerance, config.relativeTolerance) });
            if (right)
            {
                string fam = card.Definition.family.ToString();
                string explanation = EomWorkedSolution.Substitution(v);
                if (card.Definition.family == EomProblemFamily.UpwardMotion && Math.Abs(expected) < 1e-9)
                    explanation += "\nAt the highest point v = 0, but a is still \u221210 m/s\u00b2 \u2014 gravity keeps acting.";
                else if (card.Definition.family == EomProblemFamily.UpwardMotion)
                    explanation += "\na stays \u221210 m/s\u00b2 the whole time; the ball is still rising.";
                card.MarkSolved(explanation);
                if (!solvedFamilies.Contains(fam)) solvedFamilies.Add(fam);
                if (hatch != null) hatch.SetProgress(SolvedCount, cards.Length);
                if (audioFx != null) audioFx.Play(EomSound.Success);
                if (TaskSolved != null) TaskSolved(fam);
                if (SolvedCount == cards.Length) Finish();
                else
                {
                    for (int k = 0; k < cards.Length; k++) if (!cards[k].Solved) { SelectCard(k); break; }
                }
                return EomSubmitOutcome.Correct;
            }
            // wrong: feedback first, then unseen equivalent numbers for THIS card only
            if (retry != null) retry.RecordFailure(2, v.id);
            string hint = WrongAnswerHint(card, value);
            if (audioFx != null) audioFx.Play(EomSound.Error);
            var def = card.Definition;
            string nextId;
            if (def.ordered || selector == null) { nextId = def.NextAfter(v.id); if (selector != null) selector.MarkUsed("escape-" + def.family, nextId); }
            else nextId = selector.Next("escape-" + def.family, def.Ids());
            var next = def.Find(nextId);
            card.Show(def, next);
            card.SetFeedback(hint + "\nNew numbers on this card \u2014 try again.", Bad);
            if (workbench != null) workbench.ResetCard(i);
            return EomSubmitOutcome.Incorrect;
        }

        /// <summary>Failure code for the agent (prompts.py): wrong_equation, sign_error, forgot_u or wrong_value.</summary>
        public static string Reason(EomProblemVariant v, double value, int equation, double abs, double rel)
        {
            double expected = EomKinematicsMath.Solve(v);
            if (equation >= 0 && !EomEquationApplicability.IsDirect((EomEquationId)equation, v.knownMask, v.unknown)) return "wrong_equation";
            if (Math.Abs(expected) > 1e-9 && EomAnswerEvaluator.IsCorrect(-value, expected, abs, rel)) return "sign_error";
            if (v.family == EomProblemFamily.UpwardMotion && value < 0 && expected >= 0) return "sign_error";
            if (v.unknown == EomQuantity.V && v.IsKnown(EomQuantity.T) && Math.Abs(v.u) > 1e-9 && EomAnswerEvaluator.IsCorrect(value, v.a * v.t, abs, rel)) return "forgot_u";
            return "wrong_value";
        }

        string WrongAnswerHint(EomProblemCard card, double value)
        {
            var v = card.Variant;
            int sel = workbench != null ? workbench.Equation(card.index) : -1;
            if (sel >= 0 && !EomEquationApplicability.IsDirect((EomEquationId)sel, v.knownMask, v.unknown))
                return EomEquationApplicability.Explain((EomEquationId)sel, v.knownMask, v.unknown);
            if (v.family == EomProblemFamily.UpwardMotion && value < 0 && EomKinematicsMath.Solve(v) >= 0)
                return "Check the sign: upward is positive and the ball is still moving up (or momentarily stopped).";
            if (v.family == EomProblemFamily.ZeroAccelerationDisplacement) return "With a = 0 the \u00bdat\u00b2 term is zero, so s = ut.";
            return "Not quite. " + EomHintController.KnownUnknown(v);
        }

        public string ShowHint()
        {
            if (!CanAct || ActiveCard < 0) return null;
            var card = cards[ActiveCard];
            if (card.Solved) return null;
            string h = EomHintController.ForProblem(card.Variant, hintLevels[ActiveCard]);
            hintLevels[ActiveCard] = Mathf.Min(hintLevels[ActiveCard] + 1, EomHintController.MaxLevel);
            if (presenter != null) presenter.SetFeedback("Hint: " + h, Neutral);
            if (HintShown != null) HintShown();
            return h;
        }

        public List<string> SolvedFamilies() { return new List<string>(solvedFamilies); }

        void Finish()
        {
            Active = false;
            if (hatch != null) hatch.Unlock();
            if (audioFx != null) audioFx.Play(EomSound.Hatch);
            if (presenter != null) presenter.SetFeedback("3/3 solved \u2014 the hatch is open.", Good);
            if (Completed != null) Completed();
        }

        public EomLevelResult Result()
        {
            int attempts = 0;
            foreach (var c in cards) attempts += c.Attempts;
            return new EomLevelResult
            {
                level = 2, success = true, title = "LEVEL 2 COMPLETE",
                concept = "Choose the equation whose quantities are all given except the unknown, keep signs on a declared axis.",
                evidence = "3/3 problems solved in " + attempts + " scored submissions.\nUpward motion: v can be 0 while a = \u221210 m/s\u00b2."
            };
        }
    }
}