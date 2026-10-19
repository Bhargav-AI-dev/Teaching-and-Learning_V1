using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>One escape-room task card: wording, "v = ?" label, BLANK answer box with a fixed unit, SUBMIT and a feedback line.</summary>
    public sealed class EomProblemCard : MonoBehaviour
    {
        public int index;
        public TMP_Text prompt;
        public TMP_Text unknownLabel;
        public TMP_Text answerText;
        public TMP_Text unitLabel;
        public TMP_Text feedback;
        public EomPressButton selectButton;
        public EomPressButton submitButton;
        public Renderer activeFrame;
        public Renderer answerBox;

        public EomProblemVariant Variant { get; private set; }
        public EomProblemDefinition Definition { get; private set; }
        public bool Solved { get; private set; }
        public readonly EomNumericEntry Entry = new EomNumericEntry();
        public int Attempts { get; set; }
        MaterialPropertyBlock mpb;

        public void Show(EomProblemDefinition def, EomProblemVariant v)
        {
            Definition = def; Variant = v; Solved = false;
            Entry.Clear();
            if (prompt != null) prompt.text = v.text;
            if (unknownLabel != null) unknownLabel.text = EomEquationApplicability.Symbol(v.unknown) + " = ?";
            if (unitLabel != null) unitLabel.text = v.Unit;
            SetFeedback(string.Empty, Color.white);
            RefreshEntry();
            if (submitButton != null) submitButton.SetInteractable(true);
            Tint(answerBox, Color.white);
        }

        public void RefreshEntry() { if (answerText != null) answerText.text = Entry.Display; }

        public void SetFeedback(string text, Color c) { if (feedback != null) { feedback.text = text; feedback.color = c; } }

        public void SetHighlighted(bool on)
        {
            if (activeFrame != null) activeFrame.enabled = on;
            if (selectButton != null) selectButton.SetSelected(on);
        }

        public void MarkSolved(string explanation)
        {
            Solved = true;
            SetFeedback(explanation, new Color(0.35f, 0.95f, 0.45f));
            if (submitButton != null) submitButton.SetInteractable(false);
            Tint(answerBox, new Color(0.7f, 1f, 0.75f));
        }

        void Tint(Renderer r, Color c)
        {
            if (r == null) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c);
            r.SetPropertyBlock(mpb);
        }
    }
}