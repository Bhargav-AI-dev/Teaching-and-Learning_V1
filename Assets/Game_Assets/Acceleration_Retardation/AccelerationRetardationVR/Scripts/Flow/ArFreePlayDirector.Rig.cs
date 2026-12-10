using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    // Restart, pause, comfort settings and the rig.
    public sealed partial class ArFreePlayDirector
    {
        /// <summary>Restarts the current mission (pause menu, Shift+R). Uses no chance.</summary>
        public void ResetAttempt()
        {
            var p = states.Phase;
            if (p != ArMissionPhase.Card && p != ArMissionPhase.Flying && p != ArMissionPhase.Hover && p != ArMissionPhase.Alert) return;
            timer.Cancel();
            SetupAttempt(variant);
        }

        public void TogglePause()
        {
            if (!initialised || transitioning) return;
            if (comfortPanel.IsShown) { CloseComfort(); return; }
            paused = !paused;
            if (paused)
            {
                if (logger != null) logger.Paused();
                if (sim.IsRunning) sim.Paused = true;
                pausePanel.ShowPaused(sim.IsRunning);
            }
            else
            {
                if (sim.IsRunning) sim.Paused = states.Phase == ArMissionPhase.Hover;
                pausePanel.Hide();
            }
        }

        void OnPauseRestart()
        {
            if (paused) TogglePause();
            ResetAttempt();
        }

        void OpenComfort()
        {
            pausePanel.Hide();
            comfortPanel.Show();
        }

        void CloseComfort()
        {
            comfortPanel.Hide();
            if (paused) pausePanel.ShowPaused(sim.IsRunning);
        }

        void ExitLesson()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void ToggleGraph()
        {
            graphVisible = !graphVisible;
            if (board != null && board.graphBoard != null) board.graphBoard.gameObject.SetActive(graphVisible);
        }

        /// <summary>Applies every accessibility option to the systems that use it.</summary>
        public void ApplySettings()
        {
            if (settings == null) return;
            router.ApplySettings();
            sim.landingAssist = settings.landingAssist;
            console.ApplyLayout(settings.leftHandedLayout);
            hud.ApplyAccessibility();
            if (haptics != null) haptics.settings = settings;
        }

        /// <summary>Recentre: back to the console spot; with a headset the rig is also shifted and yawed so the head lands on the design eye pose.</summary>
        public void Recenter()
        {
            if (locomotion != null) locomotion.ResetToConsole();
            if (desktop != null) desktop.ResetLook();
            if (xrOrigin == null || cameraTransform == null || comfortFrame == null) return;
            if (!UnityEngine.XR.XRSettings.isDeviceActive) return;
            float yaw = comfortFrame.eulerAngles.y - cameraTransform.eulerAngles.y;
            xrOrigin.RotateAround(cameraTransform.position, Vector3.up, yaw);
            Vector3 shift = comfortFrame.position - cameraTransform.position;
            if (!settings.seatedMode) shift.y = 0f;
            xrOrigin.position += shift;
        }
    }
}