using System;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Pause popup with RESUME and the comfort/accessibility toggles (seated height, generous tolerance,
    /// haptics). UI input stays live while the feature clock is paused.</summary>
    public sealed class UniformPausePanel : UniformModalPanel
    {
        [SerializeField] internal UniformUIButton seatedButton;
        [SerializeField] internal UniformUIButton generousButton;
        [SerializeField] internal UniformUIButton hapticsButton;
        [SerializeField] internal UniformUIButton turnButton;

        public event Action SeatedToggled;
        public event Action GenerousToggled;
        public event Action HapticsToggled;
        public event Action TurnToggled;

        protected override void Awake()
        {
            base.Awake();
            if (seatedButton != null) seatedButton.Pressed += () => SeatedToggled?.Invoke();
            if (generousButton != null) generousButton.Pressed += () => GenerousToggled?.Invoke();
            if (hapticsButton != null) hapticsButton.Pressed += () => HapticsToggled?.Invoke();
            if (turnButton != null) turnButton.Pressed += () => TurnToggled?.Invoke();
        }

        public void Refresh(UniformMotionSessionProgress p)
        {
            if (seatedButton != null) { seatedButton.SetLabel(p.seated ? "HEIGHT: SEATED" : "HEIGHT: STANDING"); seatedButton.Selected = p.seated; }
            if (generousButton != null) { generousButton.SetLabel(p.generousTolerance ? "TOLERANCE: GENEROUS" : "TOLERANCE: NORMAL"); generousButton.Selected = p.generousTolerance; }
            if (hapticsButton != null) { hapticsButton.SetLabel(p.hapticsEnabled ? "HAPTICS: ON" : "HAPTICS: OFF"); hapticsButton.Selected = p.hapticsEnabled; }
            if (turnButton != null) { turnButton.SetLabel(p.smoothTurn ? "TURN: SMOOTH" : "TURN: SNAP 45\u00B0"); turnButton.Selected = p.smoothTurn; }
        }
    }
}