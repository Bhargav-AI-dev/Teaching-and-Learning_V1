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
        }

        public void SetPrimaryLabel(string label) { if (primaryButton != null) primaryButton.SetLabel(label); }

        public void ShowCard(ArRocketMissionDefinition def, ArRocketMissionVariant v, int chanceNumber, int maxChances, int pick)
        {
            Show();
            title.text = def.title;
            if (v.kind == ArMissionKind.Landing)
            {
                body.text = def.objective + "\n" + def.axisStatement + "\n" + v.announcement + "\n"
                    + "<color=#FFC928>Success: touch down at 0 to 2 m/s, within 1.5 m of the pad centre and 8 degrees of upright.</color>\n"
                    + "Press START, then pull the BRAKE / RETRO lever (arrow keys: Up/Down brake, Left/Right align).";
                pickText.text = string.Empty;
                SetPrimaryLabel("START");
            }
            else
            {
                body.text = ArFreePlayFeedback.MissionCardBody(v);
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
        public void ShowHover(ArRocketMissionDefinition def, ArRocketMissionVariant v, int chanceNumber, int maxChances, int pick)
        {
            Show();
            title.text = "HOVERING  " + ArFailureFeedbackFormatter.Num(v.hoverAltitude, "0") + " m";
            body.text = ArFreePlayFeedback.HoverBody(v);
            pickText.text = ArFreePlayFeedback.PickLine(v, pick);
            footer.text = "CHANCE " + chanceNumber + " OF " + maxChances + "   MISSION " + v.variantId;
            SetPrimaryLabel("CLIMB");
        }
    }
}