using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>The level briefing: objective and targets, the hearts, Start, the optional Earn Life checkpoint, Help
    /// (worked example) and the crossing presentation choice.</summary>
    public sealed class SkyBridgeBriefingView : SkyBridgePanel
    {
        public TMP_Text title;
        public TMP_Text body;
        public SkyBridgeLifeView lives;
        public SkyBridgeButtonLabel start;
        public SkyBridgeButtonLabel earnLife;
        public SkyBridgeButtonLabel help;
        public SkyBridgeButtonLabel comfort;

        public event Action StartPressed, EarnLifePressed, HelpPressed, ComfortPressed;

        void Awake()
        {
            start.button.onClick.AddListener(() => StartPressed?.Invoke());
            earnLife.button.onClick.AddListener(() => EarnLifePressed?.Invoke());
            help.button.onClick.AddListener(() => HelpPressed?.Invoke());
            comfort.button.onClick.AddListener(() => ComfortPressed?.Invoke());
        }

        public void Show(string heading, string text, SkyBridgeLifeController lifeState, bool canEarn, bool hasHelp, SkyBridgeComfortMode mode)
        {
            Set(title, heading);
            Set(body, text);
            if (lives != null) lives.Show(lifeState);
            earnLife.SetVisible(canEarn);
            earnLife.SetText("Earn a life (question)");
            help.SetVisible(hasHelp);
            SetComfort(mode);
            Open();
        }

        public void SetComfort(SkyBridgeComfortMode mode)
        {
            comfort.SetText(mode == SkyBridgeComfortMode.GuidedCrossing ? "Crossing: Glide (change)" : "Crossing: Marker + fade (change)");
        }
    }
}
