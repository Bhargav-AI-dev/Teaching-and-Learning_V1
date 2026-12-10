using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>After the collapse, on the safe platform: what was entered, what was required and the substitution,
    /// the hearts, and only the recovery actions that are actually available.</summary>
    public sealed class SkyBridgeFailureView : SkyBridgePanel
    {
        public TMP_Text title;
        public TMP_Text reason;
        public TMP_Text guidance;
        public SkyBridgeLifeView lives;
        public SkyBridgeButtonLabel useLife;
        public SkyBridgeButtonLabel earnLife;
        public SkyBridgeButtonLabel restart;

        public event Action UseLifePressed, EarnLifePressed, RestartPressed;

        void Awake()
        {
            useLife.button.onClick.AddListener(() => UseLifePressed?.Invoke());
            earnLife.button.onClick.AddListener(() => EarnLifePressed?.Invoke());
            restart.button.onClick.AddListener(() => RestartPressed?.Invoke());
        }

        public void Show(SkyBridgeRepairResult result, SkyBridgeLifeController lifeState)
        {
            bool failed = !lifeState.CanRecover;
            Set(title, failed ? "<color=#FF5C52>LEVEL FAILED – RESTART LEVEL</color>" : "<color=#FF5C52>WRONG LENGTH – THE BRIDGE COLLAPSED</color>");
            Set(reason, result == null ? "" :
                "Chosen: <b>" + SkyBridgeMath.Format(result.entered) + " m</b>;  required: <b>" + SkyBridgeMath.Format(result.required) + " m</b>\n" + result.Substitution);
            string g;
            if (lifeState.HasEarned) g = "You have an earned life. Use it to try a new bridge, or restart the level.";
            else if (lifeState.NextLockedSlot >= 0) g = "Answer one concept question to earn a life, then use it to try a new bridge.";
            else g = "No recovery lives remain in this level. Restart the level to try a new bridge.";
            Set(guidance, g);
            if (lives != null) lives.Show(lifeState);
            useLife.SetVisible(lifeState.HasEarned);
            useLife.SetText("Use life & retry");
            earnLife.SetVisible(!lifeState.HasEarned && lifeState.NextLockedSlot >= 0);
            earnLife.SetText("Earn a life (question)");
            restart.SetText("Restart level");
            Open();
        }
    }
}
