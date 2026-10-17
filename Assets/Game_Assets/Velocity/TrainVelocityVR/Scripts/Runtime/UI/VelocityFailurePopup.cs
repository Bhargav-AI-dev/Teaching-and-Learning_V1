using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Blocking failure popup: the cause, one observation-based hint, WATCH ATTEMPT and CONTINUE TO NEW CHALLENGE.</summary>
    public sealed class VelocityFailurePopup : MonoBehaviour
    {
        [SerializeField] GameObject panelRoot;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text causeText;
        [SerializeField] TMP_Text hintText;
        [SerializeField] VelocityUIButton watchButton;
        [SerializeField] VelocityUIButton continueButton;
        [SerializeField] VelocityGameFlowController flow;

        public bool Visible => panelRoot != null && panelRoot.activeSelf;
        public string Cause => causeText != null ? causeText.text : string.Empty;
        public string Hint => hintText != null ? hintText.text : string.Empty;

        void OnEnable()
        {
            if (watchButton != null) watchButton.Pressed += OnWatch;
            if (continueButton != null) continueButton.Pressed += OnContinue;
        }

        void OnDisable()
        {
            if (watchButton != null) watchButton.Pressed -= OnWatch;
            if (continueButton != null) continueButton.Pressed -= OnContinue;
        }

        void OnWatch() { if (flow != null) flow.RequestWatchReplay(); }
        void OnContinue() { if (flow != null) flow.RequestNewChallenge(); }

        public void Show(VelocityFailureReport report)
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            if (titleText != null) titleText.text = "RUN STOPPED";
            if (causeText != null) causeText.text = report.Message;
            if (hintText != null) hintText.text = "<color=#FFD54A>Explanation:</color> " + report.Hint;
            if (watchButton != null) watchButton.SetLabel("WATCH ATTEMPT");
            if (continueButton != null) continueButton.SetLabel("TRY A NEW CONFIGURATION");
        }

        public void Hide() { if (panelRoot != null) panelRoot.SetActive(false); }
    }
}