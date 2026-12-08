using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Introduction, level briefing (mission + observation-based directions) and the new-variant transition card.</summary>
    public sealed class VelocityBriefingPanel : MonoBehaviour
    {
        [SerializeField] GameObject panelRoot;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text subtitleText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] VelocityUIButton continueButton;
        [SerializeField] VelocityGameFlowController flow;

        public bool Visible => panelRoot != null && panelRoot.activeSelf;
        public string Title => titleText != null ? titleText.text : string.Empty;
        public string Body => bodyText != null ? bodyText.text : string.Empty;

        void OnEnable() { if (continueButton != null) continueButton.Pressed += OnContinue; }
        void OnDisable() { if (continueButton != null) continueButton.Pressed -= OnContinue; }

        void OnContinue() { if (flow != null) flow.RequestConfirm(); }

        public void ShowIntroduction()
        {
            Set("TRAIN VELOCITY VR", "Velocity is speed in a stated direction.",
                "<color=#FFD54A>CONTROLS</color>   Operator table buttons  (VR: point and pull the trigger  |  PC: mouse click)\n"
                + "  <color=#5CFF7A>+</color> / <color=#FF7A6A>-</color>  increase / decrease speed      <color=#FFD54A>REV</color>  reverse direction (train must be stopped)\n"
                + "  <color=#5CB8FF>START</color>  begin the run      <color=#FF5A4A>BRAKE</color>  stop both trains (Level 3)\n"
                + "  Keyboard: arrow keys adjust speed and select a train,  Enter = START,  R = REV\n\n"
                + "<color=#FFD54A>SEQUENCE</color>\n"
                + "  Level 1 Same direction  >  Level 2 Different directions  >  Level 3 Opposite directions  >  Assessment\n"
                + "  The NEXT STEP panel on the operator table shows the current instruction.",
                "BEGIN");
        }
        /// <param name="values">The "SET THESE VALUES" lines for this run (Levels 2 and 3), or empty.</param>
        public void ShowBriefing(VelocityLevelDefinition definition, VelocityLevelVariant variant, VelocityVariantReason reason, string values = null)
        {
            if (definition == null) return;
            string subtitle = definition.mission;
            if (reason == VelocityVariantReason.AfterFailure) subtitle += "  \u2022  NEW CONFIGURATION";
            else if (reason == VelocityVariantReason.Review) subtitle += "  \u2022  REVIEW";
            string body = definition.briefing;
            if (variant != null && !string.IsNullOrEmpty(variant.setupNote)) body += "\n\n<color=#FFD54A>" + variant.setupNote + "</color>";
            if (!string.IsNullOrEmpty(values)) body += "\n\n" + values;
            Set(definition.title, subtitle, body, "CONTINUE");
        }

        public void ShowTransition(VelocityLevelDefinition definition)
        {
            Set("NEW CONFIGURATION", definition != null ? definition.mission : string.Empty,
                "The same concept with a new configuration.\nReview what has changed before you begin.", null);
        }

        void Set(string title, string subtitle, string body, string button)
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            if (titleText != null) titleText.text = title;
            if (subtitleText != null) subtitleText.text = subtitle;
            if (bodyText != null) bodyText.text = body;
            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(button != null);
                if (button != null) continueButton.SetLabel(button);
            }
        }

        public void Hide() { if (panelRoot != null) panelRoot.SetActive(false); }
    }
}