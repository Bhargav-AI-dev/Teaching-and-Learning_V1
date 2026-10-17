using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>LEVEL COMPLETE popup (concept, measured values, min/max, highlighted interval, reasoning, NEXT LEVEL,
    /// REPLAY WITH NEW SETUP) and the failure popup (LET'S USE THE EVIDENCE, answer, evidence, misconception,
    /// optional scaffold, TRY A NEW TRACK SETUP). The ride stays paused while it is shown.</summary>
    public sealed class NumLevelResultPopup : MonoBehaviour
    {
        public GameObject panel;
        public TMP_Text title;
        public TMP_Text body;
        public TMP_Text values;
        public NumWorldButton primary;
        public NumWorldButton secondary;
        public Renderer titleBadge;

        Action onPrimary, onSecondary;

        public bool Visible => panel != null && panel.activeSelf;
        public bool IsSuccess { get; private set; }
        public string PrimaryLabel => primary != null ? primary.Text : "";
        public string SecondaryLabel => secondary != null && secondary.gameObject.activeSelf ? secondary.Text : "";

        void Awake()
        {
            if (primary != null) primary.Pressed += () => { var a = onPrimary; Hide(); a?.Invoke(); };
            if (secondary != null) secondary.Pressed += () => { var a = onSecondary; Hide(); a?.Invoke(); };
        }

        public void ShowSuccess(int level, string concept, string measured, string minMax, string reasoning, bool last, Action next, Action replay)
        {
            IsSuccess = true;
            onPrimary = next; onSecondary = replay;
            if (panel != null) panel.SetActive(true);
            if (title != null) title.text = $"LEVEL {level} COMPLETE!";
            if (body != null) body.text = "<color=#FFC928><b>Concept learned</b></color>\n" + concept + "\n\n<color=#FFC928><b>Why</b></color>\n" + reasoning;
            if (values != null) values.text = "<color=#3FD8F0><b>Measured</b></color>\n" + measured + "\n\n" + minMax + "\n<size=80%>(highlighted on the graph)</size>";
            if (primary != null) { primary.SetVisible(true); primary.SetLabel(last ? "FINAL CHECK" : "NEXT LEVEL"); primary.SetColor(new Color(0.18f, 0.66f, 0.3f)); }
            if (secondary != null) { secondary.SetVisible(true); secondary.SetLabel("REPLAY WITH NEW SETUP"); }
        }

        public void ShowFailure(string submitted, string evidence, string misconception, string scaffold, Action retry)
        {
            IsSuccess = false;
            onPrimary = retry; onSecondary = null;
            if (panel != null) panel.SetActive(true);
            if (title != null) title.text = "LET\u2019S USE THE EVIDENCE";
            if (body != null) body.text = "<color=#FFC928><b>Your answer</b></color>\n" + submitted + "\n\n<color=#FFC928><b>What the evidence shows</b></color>\n" + misconception + (string.IsNullOrEmpty(scaffold) ? "" : "\n\n<color=#3FD8F0>" + scaffold + "</color>");
            if (values != null) values.text = "<color=#3FD8F0><b>Measured</b></color>\n" + evidence;
            if (primary != null) { primary.SetVisible(true); primary.SetLabel("TRY A NEW TRACK SETUP"); primary.SetColor(new Color(0.9f, 0.5f, 0.12f)); }
            if (secondary != null) secondary.SetVisible(false);
        }

        /// <summary>General results board (sub-level readings) with one or two buttons.</summary>
        public void ShowInfo(string titleText, string bodyText, string valuesText, string primaryLabel, Color primaryColor, Action primaryAction, string secondaryLabel, Action secondaryAction)
        {
            IsSuccess = true;
            onPrimary = primaryAction; onSecondary = secondaryAction;
            if (panel != null) panel.SetActive(true);
            if (title != null) title.text = titleText;
            if (body != null) body.text = bodyText;
            if (values != null) values.text = valuesText;
            if (primary != null) { primary.SetVisible(true); primary.SetLabel(primaryLabel); primary.SetColor(primaryColor); primary.SetMark(0); primary.Selected = false; primary.Interactable = true; }
            if (secondary != null) { bool on = !string.IsNullOrEmpty(secondaryLabel); secondary.SetVisible(on); if (on) { secondary.SetLabel(secondaryLabel); secondary.SetMark(0); secondary.Selected = false; secondary.Interactable = true; } }
        }

        public void PressPrimary() { if (Visible && primary != null) primary.Press(); }
        public void PressSecondary() { if (Visible && secondary != null && secondary.gameObject.activeSelf) secondary.Press(); }

        public void Hide() { if (panel != null) panel.SetActive(false); }
    }
}