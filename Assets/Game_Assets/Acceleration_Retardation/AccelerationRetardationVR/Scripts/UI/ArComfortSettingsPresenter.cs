using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Comfort and accessibility panel: toggles, lever sensitivity, volume. Applies changes straight to the runtime settings copy.</summary>
    public sealed class ArComfortSettingsPresenter : ArPanelBase
    {
        public enum Toggle { Seated, LeftHanded, HighContrast, LargeText, ReducedParticles, ReducedHaptics, Mute, Captions, LandingAssist, Movement }

        public TMP_Text title;
        public TMP_Text valuesText;
        public ArPushButtonInteractable[] toggleButtons = new ArPushButtonInteractable[10];
        public ArPushButtonInteractable sensitivityDown, sensitivityUp, volumeDown, volumeUp, closeButton;
        public ArAccessibilitySettings settings;

        public event Action SettingsChanged;
        public event Action ClosePressed;

        static readonly string[] Names = { "SEATED MODE", "LEFT-HANDED LAYOUT", "HIGH CONTRAST", "LARGE TEXT", "REDUCED PARTICLES", "REDUCED HAPTICS", "MUTE", "CAPTIONS", "LANDING ASSIST", "MOVEMENT" };

        public static string MovementName(ArLocomotionMode m)
        {
            switch (m)
            {
                case ArLocomotionMode.Smooth: return "SMOOTH";
                case ArLocomotionMode.Teleport: return "TELEPORT";
                default: return "SMOOTH + TELEPORT";
            }
        }

        void Awake()
        {
            for (int i = 0; i < toggleButtons.Length; i++)
            {
                int idx = i;
                if (toggleButtons[i] != null) toggleButtons[i].Pressed += b => Flip((Toggle)idx);
            }
            if (sensitivityDown != null) sensitivityDown.Pressed += b => Nudge(ref settings.leverSensitivity, -0.1f, 0.5f, 2f);
            if (sensitivityUp != null) sensitivityUp.Pressed += b => Nudge(ref settings.leverSensitivity, 0.1f, 0.5f, 2f);
            if (volumeDown != null) volumeDown.Pressed += b => Nudge(ref settings.volume, -0.1f, 0f, 1f);
            if (volumeUp != null) volumeUp.Pressed += b => Nudge(ref settings.volume, 0.1f, 0f, 1f);
            if (closeButton != null) closeButton.Pressed += b => { if (ClosePressed != null) ClosePressed(); };
        }

        void Nudge(ref float value, float delta, float lo, float hi)
        {
            value = Mathf.Clamp((float)Math.Round(value + delta, 2), lo, hi);
            Changed();
        }

        public bool Get(Toggle t)
        {
            switch (t)
            {
                case Toggle.Seated: return settings.seatedMode;
                case Toggle.LeftHanded: return settings.leftHandedLayout;
                case Toggle.HighContrast: return settings.highContrast;
                case Toggle.LargeText: return settings.largeText;
                case Toggle.ReducedParticles: return settings.reducedParticles;
                case Toggle.ReducedHaptics: return settings.reducedHaptics;
                case Toggle.Mute: return settings.muted;
                case Toggle.Captions: return settings.captions;
                case Toggle.LandingAssist: return settings.landingAssist;
                default: return settings.locomotion != ArLocomotionMode.Both;
            }
        }

        /// <summary>Flips one option and notifies listeners.</summary>
        public void Flip(Toggle t)
        {
            bool v = !Get(t);
            switch (t)
            {
                case Toggle.Seated: settings.seatedMode = v; break;
                case Toggle.LeftHanded: settings.leftHandedLayout = v; break;
                case Toggle.HighContrast: settings.highContrast = v; break;
                case Toggle.LargeText: settings.largeText = v; break;
                case Toggle.ReducedParticles: settings.reducedParticles = v; break;
                case Toggle.ReducedHaptics: settings.reducedHaptics = v; break;
                case Toggle.Mute: settings.muted = v; break;
                case Toggle.Captions: settings.captions = v; break;
                case Toggle.LandingAssist: settings.landingAssist = v; break;
                default: settings.locomotion = (ArLocomotionMode)(((int)settings.locomotion + 1) % 3); break;
            }
            Changed();
        }

        void Changed()
        {
            Refresh();
            if (SettingsChanged != null) SettingsChanged();
        }

        public override void Show()
        {
            base.Show();
            Refresh();
        }

        public void Refresh()
        {
            if (settings == null) return;
            for (int i = 0; i < toggleButtons.Length && i < Names.Length; i++)
            {
                if (toggleButtons[i] == null) continue;
                bool on = Get((Toggle)i);
                toggleButtons[i].SetLabel(i == (int)Toggle.Movement ? "MOVE:  " + MovementName(settings.locomotion) : Names[i] + ":  " + (on ? "ON" : "OFF"));
                toggleButtons[i].SetSelected(on);
            }
            if (valuesText != null)
                valuesText.text = "LEVER SENSITIVITY  " + ArFailureFeedbackFormatter.Num(settings.leverSensitivity, "0.0") + "x        VOLUME  " + ArFailureFeedbackFormatter.Num(settings.volume * 100f, "0") + " percent";
        }
    }
}
