using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>The blocking LEVEL COMPLETE summary: motion distance and time, links repaired, the interval evidence,
    /// the explanation, an optional continuous replay and Next.</summary>
    public sealed class SkyBridgeLevelCompleteView : SkyBridgePanel
    {
        public TMP_Text title;
        public TMP_Text stats;
        public TMP_Text explanation;
        public SkyBridgeEvidenceView evidence;
        public SkyBridgeButtonLabel replay;
        public SkyBridgeButtonLabel next;

        public event Action ReplayPressed, NextPressed;

        void Awake()
        {
            replay.button.onClick.AddListener(() => ReplayPressed?.Invoke());
            next.button.onClick.AddListener(() => NextPressed?.Invoke());
        }

        public void Show(int levelNumber, string statsText, string explanationText, string nextLabel, double motionSeconds)
        {
            Set(title, "LEVEL " + levelNumber + " COMPLETE");
            Set(stats, statsText);
            Set(explanation, explanationText);
            replay.SetText("Replay evidence (" + SkyBridgeMath.Format(motionSeconds) + " s)");
            next.SetText(nextLabel);
            Open();
        }
    }
}
