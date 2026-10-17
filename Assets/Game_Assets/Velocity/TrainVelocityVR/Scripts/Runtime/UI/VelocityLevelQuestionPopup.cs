using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Blocking question after a level run (Level 1: "Which train is faster?") with two answer buttons.</summary>
    public sealed class VelocityLevelQuestionPopup : MonoBehaviour
    {
        [SerializeField] GameObject panelRoot;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text promptText;
        [SerializeField] VelocityUIButton answerA;
        [SerializeField] VelocityUIButton answerB;
        [SerializeField] VelocityGameFlowController flow;

        public bool Visible => panelRoot != null && panelRoot.activeSelf;
        public VelocityUIButton AnswerA => answerA;
        public VelocityUIButton AnswerB => answerB;
        public string Prompt => promptText != null ? promptText.text : string.Empty;

        void OnEnable()
        {
            if (answerA != null) answerA.Pressed += OnA;
            if (answerB != null) answerB.Pressed += OnB;
        }

        void OnDisable()
        {
            if (answerA != null) answerA.Pressed -= OnA;
            if (answerB != null) answerB.Pressed -= OnB;
        }

        void OnA() { if (flow != null) flow.RequestLevelAnswer(0); }
        void OnB() { if (flow != null) flow.RequestLevelAnswer(1); }

        public void Show(string prompt)
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            if (titleText != null) titleText.text = "QUESTION";
            if (promptText != null) promptText.text = prompt;
            if (answerA != null) answerA.SetLabel("Train A");
            if (answerB != null) answerB.SetLabel("Train B");
        }

        public void Hide() { if (panelRoot != null) panelRoot.SetActive(false); }
    }
}