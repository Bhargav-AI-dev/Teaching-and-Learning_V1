using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Pause: resume, crossing presentation, haptics, the opt-in fall effect and a controlled level restart.
    /// The motion clock is frozen while it is open.</summary>
    public sealed class SkyBridgePauseView : SkyBridgePanel
    {
        public TMP_Text title;
        public TMP_Text note;
        public SkyBridgeButtonLabel resume;
        public SkyBridgeButtonLabel comfort;
        public SkyBridgeButtonLabel haptics;
        public SkyBridgeButtonLabel fall;
        public SkyBridgeButtonLabel restart;

        public event Action ResumePressed, ComfortPressed, HapticsPressed, FallPressed, RestartPressed;

        void Awake()
        {
            resume.button.onClick.AddListener(() => ResumePressed?.Invoke());
            comfort.button.onClick.AddListener(() => ComfortPressed?.Invoke());
            haptics.button.onClick.AddListener(() => HapticsPressed?.Invoke());
            fall.button.onClick.AddListener(() => FallPressed?.Invoke());
            restart.button.onClick.AddListener(() => RestartPressed?.Invoke());
        }

        public void Show(string message, SkyBridgeSessionProgress p, bool canRestart)
        {
            Set(title, "PAUSED");
            Set(note, message);
            Refresh(p, canRestart);
            Open();
        }

        public void Refresh(SkyBridgeSessionProgress p, bool canRestart)
        {
            resume.SetText("Resume");
            comfort.SetText(p.comfortMode == SkyBridgeComfortMode.GuidedCrossing ? "Crossing: Glide (from next crossing)" : "Crossing: Marker + fade (from next crossing)");
            haptics.SetText(p.haptics ? "Haptics: On" : "Haptics: Off");
            fall.SetText(p.fallEffect ? "On a collapse: Free fall" : "On a collapse: Fade only (comfort)");
            restart.SetVisible(canRestart);
            restart.SetText("Restart level (new bridge)");
        }
    }
}
