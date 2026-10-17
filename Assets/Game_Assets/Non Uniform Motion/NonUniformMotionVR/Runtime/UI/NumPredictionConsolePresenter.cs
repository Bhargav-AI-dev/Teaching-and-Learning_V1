using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// The question console in front of the seat. Prediction mode records the choice without judging it; challenge
    /// mode marks the answer, shows the reason, then waits for CONTINUE.
    /// </summary>
    public sealed class NumPredictionConsolePresenter : MonoBehaviour
    {
        public GameObject panel;
        public TMP_Text header;
        public TMP_Text prompt;
        public TMP_Text progress;
        public TMP_Text feedback;
        public NumWorldButton[] choices = new NumWorldButton[4];
        public NumWorldButton continueButton;

        NumQuestionDefinition question;
        Action<int> onAnswered;
        Action onContinue;
        bool reveal, locked;

        public bool Visible => panel != null && panel.activeSelf;
        public bool AwaitingAnswer => Visible && question != null && !locked;
        public bool AwaitingContinue => Visible && continueButton != null && continueButton.gameObject.activeSelf;
        public NumQuestionDefinition Question => question;

        void Awake()
        {
            for (int i = 0; i < choices.Length; i++)
            {
                int k = i;
                if (choices[i] != null) choices[i].Pressed += () => Select(k);
            }
            if (continueButton != null) continueButton.Pressed += Continue;
        }

        /// <param name="revealAfterAnswer">false = prediction (record silently), true = challenge (mark and explain).</param>
        public void Show(string headerText, NumQuestionDefinition q, string progressText, bool revealAfterAnswer, Action<int> answered, Action continued)
        {
            question = q;
            onAnswered = answered;
            onContinue = continued;
            reveal = revealAfterAnswer;
            locked = false;
            if (panel != null) panel.SetActive(true);
            if (header != null) header.text = headerText;
            if (prompt != null) prompt.text = q.prompt;
            if (progress != null) progress.text = progressText ?? "";
            if (feedback != null) feedback.text = "";
            for (int i = 0; i < choices.Length; i++)
            {
                var b = choices[i];
                if (b == null) continue;
                bool on = i < q.choices.Count;
                b.SetVisible(on);
                if (!on) continue;
                b.SetLabel($"<b>{i + 1}</b>  {q.choices[i].text}");
                b.SetMark(0);
                b.Selected = false;
                b.Interactable = true;
            }
            if (continueButton != null) continueButton.SetVisible(false);
        }

        public void ShowMessage(string headerText, string body, string buttonLabel, Action continued)
        {
            question = null;
            locked = true;
            onContinue = continued;
            if (panel != null) panel.SetActive(true);
            if (header != null) header.text = headerText;
            if (prompt != null) prompt.text = body;
            if (progress != null) progress.text = "";
            if (feedback != null) feedback.text = "";
            foreach (var b in choices) if (b != null) b.SetVisible(false);
            if (continueButton != null) { continueButton.SetVisible(true); continueButton.SetLabel(buttonLabel); continueButton.Interactable = true; }
        }

        public void Hide()
        {
            if (panel != null) panel.SetActive(false);
            question = null;
        }

        public void Select(int index)
        {
            if (question == null || locked || index < 0 || index >= question.choices.Count) return;
            locked = true;
            for (int i = 0; i < choices.Length; i++) if (choices[i] != null) choices[i].Interactable = false;
            if (choices[index] != null) choices[index].Selected = true;
            if (!reveal)
            {
                if (feedback != null) feedback.text = "Choice saved: <b>" + question.choices[index].text + "</b>. Press RIDE when you are ready.";
                if (continueButton != null) { continueButton.SetVisible(true); continueButton.SetLabel("RIDE!"); continueButton.Interactable = true; }
                onAnswered?.Invoke(index);
                return;
            }
            var c = question.choices[index];
            int correct = question.CorrectIndex;
            if (choices[index] != null) choices[index].SetMark(c.correct ? 1 : -1);
            if (!c.correct && correct >= 0 && correct < choices.Length && choices[correct] != null) choices[correct].SetMark(1);
            if (feedback != null)
                feedback.text = c.correct ? "<color=#38E070>Correct.</color> " + question.explanation
                                         : "<color=#FF6A5A>Not quite.</color> " + (string.IsNullOrEmpty(c.feedback) ? question.explanation : c.feedback);
            if (continueButton != null) { continueButton.SetVisible(true); continueButton.SetLabel("CONTINUE"); continueButton.Interactable = true; }
            onAnswered?.Invoke(index);
        }

        public void Continue()
        {
            if (!AwaitingContinue) return;
            var cb = onContinue;
            onContinue = null;
            if (continueButton != null) continueButton.SetVisible(false);
            cb?.Invoke();
        }
    }
}