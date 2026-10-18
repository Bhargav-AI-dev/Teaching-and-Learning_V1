using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Pause, retry and exit at any time.</summary>
    public sealed class ArPausePresenter : ArPanelBase
    {
        public TMP_Text title;
        public TMP_Text body;
        public ArPushButtonInteractable resumeButton, restartButton, settingsButton, exitButton;

        public event Action ResumePressed;
        public event Action RestartPressed;
        public event Action SettingsPressed;
        public event Action ExitPressed;

        void Awake()
        {
            if (resumeButton != null) resumeButton.Pressed += b => { if (ResumePressed != null) ResumePressed(); };
            if (restartButton != null) restartButton.Pressed += b => { if (RestartPressed != null) RestartPressed(); };
            if (settingsButton != null) settingsButton.Pressed += b => { if (SettingsPressed != null) SettingsPressed(); };
            if (exitButton != null) exitButton.Pressed += b => { if (ExitPressed != null) ExitPressed(); };
        }

        public void ShowPaused(bool simulationRunning)
        {
            Show();
            title.text = "PAUSED";
            body.text = simulationRunning ? "The clock and the graph are stopped." : "Resume to continue.";
        }
    }
}
