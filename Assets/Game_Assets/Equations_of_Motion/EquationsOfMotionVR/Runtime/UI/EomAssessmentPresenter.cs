using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Final check panel: one question at a time, up to four choice buttons, then a summary with a continue button.</summary>
    public sealed class EomAssessmentPresenter : MonoBehaviour
    {
        public GameObject root;
        public TMP_Text header;
        public TMP_Text prompt;
        public TMP_Text feedback;
        public EomPressButton[] choiceButtons = new EomPressButton[4];
        public EomPressButton continueButton;

        public void SetVisible(bool on) { if (root != null) root.SetActive(on); }

        public void ShowQuestion(int index, int total, string text, string[] choices)
        {
            SetVisible(true);
            if (header != null) header.text = "FINAL CHECK \u2014 QUESTION " + (index + 1) + " / " + total;
            if (prompt != null) prompt.text = text;
            if (feedback != null) feedback.text = "Choose one answer (or press 1-" + choices.Length + ").";
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                if (choiceButtons[i] == null) continue;
                bool on = i < choices.Length;
                choiceButtons[i].gameObject.SetActive(on);
                if (on) { choiceButtons[i].SetLabel((i + 1) + ".  " + choices[i]); choiceButtons[i].SetInteractable(true); choiceButtons[i].SetSelected(false); }
            }
            if (continueButton != null) continueButton.gameObject.SetActive(false);
        }

        public void ShowSummary(string title, string text, string buttonLabel)
        {
            SetVisible(true);
            if (header != null) header.text = title;
            if (prompt != null) prompt.text = text;
            if (feedback != null) feedback.text = string.Empty;
            foreach (var b in choiceButtons) if (b != null) b.gameObject.SetActive(false);
            if (continueButton != null) { continueButton.gameObject.SetActive(true); continueButton.SetLabel(buttonLabel); }
        }
    }
}