// QuestionBoard: Level 1 challenge card (QUESTION n / 5, question text, five answer buttons 0.2 .. 1.0 m/s,
// WATCH AGAIN, feedback line with a green or orange flash).
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TeachingAndLearning.StudentData;

namespace SpeedParcelSort
{
    public class QuestionBoard : MonoBehaviour
    {
        public TMP_Text header, subtitle, question, feedback;
        public PressableButton[] answers = new PressableButton[5];
        public PressableButton watchAgain;
        public PressableButton startChallenge;
        public GameObject questionGroup;
        public Graphic flashPanel;
        public event Action<float> AnswerPressed;
        public event Action WatchAgainPressed;
        public event Action StartChallengePressed;

        float flashT;
        Color flashColor;
        string[] savedLabels;
        string savedSubtitle;

        void Awake()
        {
            for (int i = 0; i < answers.Length; i++)
            {
                int idx = i;
                if (answers[i]) answers[i].onPress.AddListener(() => { if (AnswerPressed != null) AnswerPressed((float)SpeedMath.Speeds[idx]); });
            }
            if (watchAgain) watchAgain.onPress.AddListener(() => { if (WatchAgainPressed != null) WatchAgainPressed(); });
            if (startChallenge) startChallenge.onPress.AddListener(() => { if (StartChallengePressed != null) StartChallengePressed(); });
        }

        public void ShowReady()
        {
            gameObject.SetActive(true);
            if (questionGroup) questionGroup.SetActive(false);
            if (startChallenge) { startChallenge.gameObject.SetActive(true); startChallenge.glow = true; }
            if (header) header.text = "READY!";
            if (subtitle) subtitle.text = "Observation Challenge";
            if (question) question.text = "You timed 0.2, 0.6 and 1.0 m/s. Press START CHALLENGE (or the green START dome).";
            if (feedback) feedback.text = "";
        }

        public void ShowQuestion(int n, int total, string kindTitle, string text)
        {
            gameObject.SetActive(true);
            if (questionGroup) questionGroup.SetActive(true);
            if (startChallenge) startChallenge.gameObject.SetActive(false);
            if (header) header.text = "QUESTION " + n + " / " + total;
            if (subtitle) subtitle.text = kindTitle;
            if (question) question.text = text;
            if (feedback) feedback.text = "";
        }

        public void SetAnswersEnabled(bool on)
        {
            foreach (var a in answers) if (a) { a.SetLocked(!on); a.SetSelected(false); }
        }

        /// "How sure are you?" on the first three answer buttons (ConfidenceAsk); the others hide until EndConfidence.
        public void AskConfidence()
        {
            savedLabels = new string[answers.Length];
            for (int i = 0; i < answers.Length; i++)
            {
                if (!answers[i]) continue;
                savedLabels[i] = answers[i].label ? answers[i].label.text : "";
                bool shown = i < ConfidenceAsk.Labels.Length;
                answers[i].gameObject.SetActive(shown);
                if (shown) { answers[i].SetLabel(ConfidenceAsk.Labels[i]); answers[i].SetSelected(false); answers[i].SetLocked(false); }
            }
            if (subtitle) { savedSubtitle = subtitle.text; subtitle.text = ConfidenceAsk.Prompt; }
        }

        public void EndConfidence()
        {
            if (savedLabels == null) return;
            for (int i = 0; i < answers.Length; i++)
                if (answers[i]) { answers[i].gameObject.SetActive(true); answers[i].SetLabel(savedLabels[i]); }
            if (subtitle) subtitle.text = savedSubtitle;
            savedLabels = null;
        }

        public void SetWatchAgain(bool visible, int left)
        {
            if (!watchAgain) return;
            watchAgain.gameObject.SetActive(visible);
            watchAgain.SetLabel("WATCH AGAIN (" + left + ")");
            watchAgain.SetLocked(left <= 0);
        }

        public void Feedback(string text, bool correct, float chosen)
        {
            if (feedback) { feedback.text = text; feedback.color = correct ? new Color(0.5f, 1f, 0.6f) : new Color(1f, 0.7f, 0.35f); }
            flashColor = correct ? new Color(0.18f, 0.75f, 0.36f, 0.55f) : new Color(1f, 0.54f, 0.12f, 0.55f);
            flashT = 0.6f;
            foreach (var a in answers) if (a) { a.SetSelected(a.label && a.label.text == SpeedMath.Mps(chosen)); a.SetLocked(true); }
        }

        void Update()
        {
            if (!flashPanel) return;
            if (flashT > 0f)
            {
                flashT -= Time.deltaTime;
                var c = flashColor; c.a *= Mathf.Clamp01(flashT / 0.6f);
                flashPanel.color = c;
            }
            else if (flashPanel.color.a != 0f) flashPanel.color = new Color(0, 0, 0, 0);
        }
    }
}