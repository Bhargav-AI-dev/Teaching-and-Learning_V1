using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// The single repair panel for the gap in front of the player: "BUILD MISSING LINK k", the given average speed and
    /// crossing time, d = v × t, and three length choices with BUILD LINK. Help explains the symbols, never a value.
    /// </summary>
    public sealed class SkyBridgeFormulaPopup : SkyBridgePanel
    {
        public TMP_Text title;
        public TMP_Text givens;
        public TMP_Text formula;
        public TMP_Text helpText;
        [Tooltip("How to answer with the controllers; hidden while the help text is open.")]
        public TMP_Text controlsHint;
        public SkyBridgeButtonLabel helpButton;
        public SkyBridgeChoicePad choices;

        public event Action HelpOpened;

        void Awake()
        {
            if (helpButton != null) helpButton.button.onClick.AddListener(ToggleHelp);
        }

        public void Show(SkyBridgeSegmentData segment, int fixCount, double[] options)
        {
            Set(title, "BUILD MISSING LINK " + segment.repairNumber + "  <size=70%><color=#A9B8D6>(Fix " + segment.repairNumber + " of " + fixCount + ")</color></size>");
            Set(givens, "Average speed  v = <color=#FFCC4D>" + SkyBridgeMath.Format(segment.speed) + " m/s</color>\nCrossing time  t = <color=#FFCC4D>" +
                        SkyBridgeMath.Format(segment.duration) + " s</color>");
            Set(formula, "Formula:  d = v × t");
            if (helpText != null) helpText.gameObject.SetActive(false);
            if (controlsHint != null) controlsHint.gameObject.SetActive(true);
            if (helpButton != null) helpButton.SetText("Help");
            Open();
            if (choices != null) choices.Arm(options);
        }

        public void ToggleHelp()
        {
            if (helpText == null) return;
            bool on = !helpText.gameObject.activeSelf;
            helpText.gameObject.SetActive(on);
            if (controlsHint != null) controlsHint.gameObject.SetActive(!on);
            helpText.text = "d is the length of this missing link, in metres.  v is the average speed for this interval (m/s).\n" +
                            "t is how long this interval lasts (s).  Multiply v by t, then pick that length.";
            if (helpButton != null) helpButton.SetText(on ? "Hide help" : "Help");
            if (on) HelpOpened?.Invoke();
        }

        public override void Hide()
        {
            if (choices != null) choices.Disarm();
            base.Hide();
        }
    }
}
