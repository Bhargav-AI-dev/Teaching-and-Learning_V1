using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Final check panel: one of three questions at a time ("Question 2 of 3"), answer choices, feedback after
    /// submission, then the routing result.</summary>
    public sealed class NumFinalQuizPresenter : MonoBehaviour
    {
        public GameObject panel;
        public TMP_Text header;
        public TMP_Text progress;
        public TMP_Text prompt;
        public TMP_Text feedback;
        public NumWorldButton[] choices = new NumWorldButton[4];
        public NumWorldButton nextButton;

        Action<int> onAnswer;
        Action onNext;
        NumQuestionDefinition question;
        bool locked;

        public bool Visible => panel != null && panel.activeSelf;
        public bool AwaitingAnswer => Visible && question != null && !locked;
        public bool AwaitingNext => Visible && nextButton != null && nextButton.gameObject.activeSelf;

        void Awake()
        {
            for (int i = 0; i < choices.Length; i++) { int k = i; if (choices[i] != null) choices[i].Pressed += () => Select(k); }
            if (nextButton != null) nextButton.Pressed += Next;
        }

        public void ShowQuestion(int index, int count, NumQuestionDefinition q, Action<int> answered, Action next)
        {
            question = q; onAnswer = answered; onNext = next; locked = false;
            if (panel != null) panel.SetActive(true);
            if (header != null) header.text = "FINAL CHECK";
            if (progress != null) progress.text = $"Question {index + 1} of {count}";
            if (prompt != null) prompt.text = q.prompt;
            if (feedback != null) feedback.text = "";
            for (int i = 0; i < choices.Length; i++)
            {
                var b = choices[i];
                if (b == null) continue;
                bool on = i < q.choices.Count;
                b.SetVisible(on);
                if (!on) continue;
                b.SetLabel($"<b>{i + 1}</b>  {q.choices[i].text}");
                b.SetMark(0); b.Selected = false; b.Interactable = true;
            }
            if (nextButton != null) nextButton.SetVisible(false);
        }

        public void Select(int index)
        {
            if (question == null || locked || index < 0 || index >= question.choices.Count) return;
            locked = true;
            foreach (var b in choices) if (b != null) b.Interactable = false;
            bool ok = question.choices[index].correct;
            if (choices[index] != null) choices[index].SetMark(ok ? 1 : -1);
            int c = question.CorrectIndex;
            if (!ok && c >= 0 && c < choices.Length && choices[c] != null) choices[c].SetMark(1);
            if (feedback != null) feedback.text = (ok ? "<color=#38E070>Correct.</color> " : "<color=#FF6A5A>Not quite.</color> ") + question.explanation;
            if (nextButton != null) { nextButton.SetVisible(true); nextButton.SetLabel("NEXT"); nextButton.Interactable = true; }
            onAnswer?.Invoke(index);
        }

        public void ShowResult(int score, string routeText, string buttonLabel, Action next)
        {
            question = null; locked = true; onNext = next;
            if (panel != null) panel.SetActive(true);
            if (header != null) header.text = "FINAL CHECK RESULT";
            if (progress != null) progress.text = $"Score: {score} / 3";
            if (prompt != null) prompt.text = routeText;
            if (feedback != null) feedback.text = "";
            foreach (var b in choices) if (b != null) b.SetVisible(false);
            if (nextButton != null) { nextButton.SetVisible(true); nextButton.SetLabel(buttonLabel); nextButton.Interactable = true; }
        }

        public void Next()
        {
            if (!AwaitingNext) return;
            var cb = onNext; onNext = null;
            if (nextButton != null) nextButton.SetVisible(false);
            cb?.Invoke();
        }

        public void Hide() { if (panel != null) panel.SetActive(false); question = null; }
    }
}