using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>The mission card: mass, target and time with the distance / time / speed hints, the learner's current dial pick, the chance counter and the big LAUNCH button.</summary>
    public sealed class ArMissionCardPresenter : ArPanelBase
    {
        public TMP_Text title;
        public TMP_Text body;
        public TMP_Text pickText;
        public TMP_Text footer;
        public ArPushButtonInteractable primaryButton;

        public event Action PrimaryPressed;

        void Awake()
        {
            if (primaryButton != null) primaryButton.Pressed += b => { if (PrimaryPressed != null) PrimaryPressed(); };
            // the landing card shows a planned tip on the pick line: let a long one shrink instead of spilling over
            if (pickText != null) { pickText.enableAutoSizing = true; pickText.fontSizeMax = pickText.fontSize; pickText.fontSizeMin = pickText.fontSize * 0.55f; }
        }

        public void SetPrimaryLabel(string label) { if (primaryButton != null) primaryButton.SetLabel(label); }

        /// <summary>tip: a student's planned tip (ArPlanLoader.TipText), or null.</summary>
        public void ShowCard(ArRocketMissionDefinition def, ArRocketMissionVariant v, int chanceNumber, int maxChances, int pick, string tip = null)
        {
            Show();
            title.text = def.title;
            if (v.kind == ArMissionKind.Landing)
            {
                body.text = def.objective + "\n" + def.axisStatement + "\n" + v.announcement + "\n"
                    + "<color=#FFC928>Choose the BRAKE SETTING (right thumbstick DOWN = stronger, UP = weaker, or + and -), then press LAND.</color>\n"
                    + "Speed must fall from " + v.startSpeed.ToString("0") + " to " + v.targetSpeed.ToString("0") + " m/s in " + v.durationSeconds.ToString("0") + " s:  "
                    + "a = (v - u) / t = (" + v.targetSpeed.ToString("0") + " - " + v.startSpeed.ToString("0") + ") / " + v.durationSeconds.ToString("0") + " = ?";
                pickText.text = string.IsNullOrEmpty(tip) ? string.Empty : "<color=#39E26A>" + tip + "</color>";
                SetPrimaryLabel("LAND");
            }
            else
            {
                body.text = ArFreePlayFeedback.MissionCardBody(v, tip);
                pickText.text = ArFreePlayFeedback.PickLine(v, pick);
                SetPrimaryLabel("LAUNCH");
            }
            footer.text = "CHANCE " + chanceNumber + " OF " + maxChances + "   MISSION " + v.variantId;
        }

        public void SetPick(ArRocketMissionVariant v, int pick)
        {
            if (pickText != null && v.kind != ArMissionKind.Landing) pickText.text = ArFreePlayFeedback.PickLine(v, pick);
        }

        /// <summary>Level 2, while the rocket hovers: the short climb prompt with the live pick.</summary>
        public void ShowHover(ArRocketMissionDefinition def, ArRocketMissionVariant v, int chanceNumber, int maxChances, int pick, string tip = null)
        {
            Show();
            title.text = "HOVERING  " + ArFailureFeedbackFormatter.Num(v.hoverAltitude, "0") + " m";
            body.text = ArFreePlayFeedback.HoverBody(v, tip);
            pickText.text = ArFreePlayFeedback.PickLine(v, pick);
            footer.text = "CHANCE " + chanceNumber + " OF " + maxChances + "   MISSION " + v.variantId;
            SetPrimaryLabel("CLIMB");
        }
    }
}