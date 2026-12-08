using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Blocking LEVEL COMPLETE popup with the concept explanation, NEXT LEVEL and REPLAY SUCCESS.</summary>
    public sealed class VelocityLevelCompletePopup : MonoBehaviour
    {
        [SerializeField] GameObject panelRoot;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] TMP_Text debriefText;
        [SerializeField] VelocityUIButton nextButton;
        [SerializeField] VelocityUIButton replayButton;
        [SerializeField] VelocityGameFlowController flow;

        public bool Visible => panelRoot != null && panelRoot.activeSelf;
        public string Title => titleText != null ? titleText.text : string.Empty;
        public string NextLabel => nextButton != null ? nextButton.Label : string.Empty;

        void OnEnable()
        {
            if (nextButton != null) nextButton.Pressed += OnNext;
            if (replayButton != null) replayButton.Pressed += OnReplay;
        }

        void OnDisable()
        {
            if (nextButton != null) nextButton.Pressed -= OnNext;
            if (replayButton != null) replayButton.Pressed -= OnReplay;
        }

        void OnNext() { if (flow != null) flow.RequestNextLevel(); }
        void OnReplay() { if (flow != null) flow.RequestReplaySuccess(); }

        public void Show(VelocityLevelDefinition definition, VelocitySuccessReport report, bool lastLevel) { Show(definition, report, lastLevel, null, null); }

        /// <summary><paramref name="title"/> and <paramref name="nextLabel"/> replace the defaults when not null (a level that needs more successes).</summary>
        public void Show(VelocityLevelDefinition definition, VelocitySuccessReport report, bool lastLevel, string title, string nextLabel)
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            if (titleText != null && definition != null) titleText.text = definition.successTitle;
            if (bodyText != null && definition != null) bodyText.text = definition.successBody;
            if (debriefText != null) debriefText.text = report.Debrief;
            if (nextButton != null) nextButton.SetLabel(nextLabel ?? (lastLevel ? "BEGIN FINAL ASSESSMENT" : "NEXT LEVEL"));
            if (titleText != null && title != null) titleText.text = title;
            if (replayButton != null) replayButton.SetLabel("REPLAY SUCCESS");
        }

        public void Hide() { if (panelRoot != null) panelRoot.SetActive(false); }
    }
}