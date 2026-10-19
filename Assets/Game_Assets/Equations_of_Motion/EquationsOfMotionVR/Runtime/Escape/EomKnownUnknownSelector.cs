using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Shared workbench for the active card: tick the KNOWN quantities, pick the UNKNOWN, pick the EQUATION.
    /// Marks are stored per card. Choosing an equation gives missing-variable feedback computed from the card's data.
    /// </summary>
    public sealed class EomKnownUnknownSelector : MonoBehaviour
    {
        public EomPressButton[] knownButtons = new EomPressButton[5];   // indexed by EomQuantity
        public EomPressButton[] unknownButtons = new EomPressButton[5]; // indexed by EomQuantity (u unused)
        public EomPressButton[] equationButtons = new EomPressButton[3];
        public EomEscapeController escape;

        sealed class Marks { public int known; public int unknown = -1; public int equation = -1; }
        readonly Dictionary<int, Marks> marks = new Dictionary<int, Marks>();
        int card = -1;
        bool wired;

        void Awake() { Wire(); }

        public void Wire()
        {
            if (wired) return;
            wired = true;
            for (int i = 0; i < knownButtons.Length; i++) { int q = i; if (knownButtons[i] != null) knownButtons[i].Pressed += b => ToggleKnown((EomQuantity)q); }
            for (int i = 0; i < unknownButtons.Length; i++) { int q = i; if (unknownButtons[i] != null) unknownButtons[i].Pressed += b => SetUnknown((EomQuantity)q); }
            for (int i = 0; i < equationButtons.Length; i++) { int e = i; if (equationButtons[i] != null) equationButtons[i].Pressed += b => SetEquation((EomEquationId)e); }
        }

        Marks M(int c) { Marks m; if (!marks.TryGetValue(c, out m)) { m = new Marks(); marks[c] = m; } return m; }

        public void ResetAll() { marks.Clear(); Refresh(); }
        public void ResetCard(int c) { marks.Remove(c); if (c == card) Refresh(); }

        public void ShowCard(int c) { card = c; Refresh(); }

        bool Usable { get { return card >= 0 && escape != null && escape.CanAct; } }

        public void ToggleKnown(EomQuantity q)
        {
            if (!Usable) return;
            M(card).known ^= EomEquationApplicability.Bit(q);
            Refresh();
        }

        public void SetUnknown(EomQuantity q)
        {
            if (!Usable) return;
            M(card).unknown = (int)q;
            Refresh();
        }

        public void SetEquation(EomEquationId e)
        {
            if (!Usable) return;
            M(card).equation = (int)e;
            Refresh();
            var v = escape.ActiveVariant;
            if (v != null) escape.ShowWorkbenchFeedback(EomEquationApplicability.Explain(e, v.knownMask, v.unknown), EomEquationApplicability.IsDirect(e, v.knownMask, v.unknown));
        }

        public int KnownMask(int c) { return M(c).known; }
        public int Unknown(int c) { return M(c).unknown; }
        public int Equation(int c) { return M(c).equation; }

        void Refresh()
        {
            var m = card >= 0 ? M(card) : new Marks();
            for (int i = 0; i < knownButtons.Length; i++) if (knownButtons[i] != null) knownButtons[i].SetSelected((m.known & (1 << i)) != 0);
            for (int i = 0; i < unknownButtons.Length; i++) if (unknownButtons[i] != null) unknownButtons[i].SetSelected(m.unknown == i);
            for (int i = 0; i < equationButtons.Length; i++) if (equationButtons[i] != null) equationButtons[i].SetSelected(m.equation == i);
        }
    }
}