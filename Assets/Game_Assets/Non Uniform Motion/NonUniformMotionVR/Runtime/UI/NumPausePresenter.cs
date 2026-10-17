using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Pause and comfort panel: RESUME, RECENTER, vignette, horizon, reduced speed, audio, haptics, CREDITS and
    /// EMERGENCY STOP.</summary>
    public sealed class NumPausePresenter : MonoBehaviour
    {
        public GameObject panel;
        public TMP_Text status;
        public NumWorldButton resume, recenter, vignette, horizon, reducedSpeed, audioButton, haptics, credits, emergency;
        public NumComfortController comfort;

        public event Action ResumeRequested, RecenterRequested, CreditsRequested, EmergencyRequested;
        public bool Visible => panel != null && panel.activeSelf;

        void Awake()
        {
            if (resume != null) resume.Pressed += () => ResumeRequested?.Invoke();
            if (recenter != null) recenter.Pressed += () => RecenterRequested?.Invoke();
            if (credits != null) credits.Pressed += () => CreditsRequested?.Invoke();
            if (emergency != null) emergency.Pressed += () => EmergencyRequested?.Invoke();
            if (vignette != null) vignette.Pressed += () => { comfort.CycleVignette(); Refresh(); };
            if (horizon != null) horizon.Pressed += () => { comfort.CycleStabilization(); Refresh(); };
            if (reducedSpeed != null) reducedSpeed.Pressed += () => { comfort.ToggleReducedSpeed(); Refresh(); };
            if (audioButton != null) audioButton.Pressed += () => { comfort.CycleAudio(); Refresh(); };
            if (haptics != null) haptics.Pressed += () => { comfort.CycleHaptics(); Refresh(); };
        }

        public void Show(bool rideActive)
        {
            if (panel != null) panel.SetActive(true);
            if (emergency != null) emergency.SetVisible(rideActive);
            Refresh();
        }

        public void Hide() { if (panel != null) panel.SetActive(false); }

        public void Refresh()
        {
            if (comfort == null) return;
            if (vignette != null) vignette.SetLabel("VIGNETTE: " + comfort.vignetteLevel.ToString().ToUpperInvariant());
            if (horizon != null) horizon.SetLabel("HORIZON LOCK: " + Mathf.RoundToInt(comfort.horizonStabilization * 100f) + "%");
            if (reducedSpeed != null) reducedSpeed.SetLabel(comfort.reducedSpeed ? "SLOW RIDE: ON" : "SLOW RIDE: OFF");
            if (audioButton != null) audioButton.SetLabel("SOUND: " + Mathf.RoundToInt(comfort.audioVolume * 100f) + "%");
            if (haptics != null) haptics.SetLabel("HAPTICS: " + Mathf.RoundToInt(comfort.hapticIntensity * 100f) + "%");
            if (status != null) status.text = comfort.reducedSpeed ? "Slow ride applies from the next run: the whole ride happens slower and every number shown is the real speed of that slower motion." : "Settings apply immediately unless noted.";
        }
    }
}