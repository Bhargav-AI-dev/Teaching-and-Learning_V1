using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Pause overlay: resume, repeat instructions, restart trial (with confirmation) and in-session comfort settings.</summary>
    public sealed class NSPauseMenu : MonoBehaviour
    {
        public GameObject root;
        public NSComfortOptions options;
        public Button resumeButton;
        public Button restartButton;
        public TMP_Text restartLabel;
        public Button menuButton;
        public Button vignetteButton;
        public Button snapButton;
        public Button speedButton;
        public Button handButton;
        public Button hapticsButton;
        public Button soundButton;
        public Button heightButton;
        public Button punchButton;
        [Tooltip("Shows the current level intro again (until OK).")]
        public Button repeatButton;

        public event Action ResumeRequested;
        public event Action RestartRequested;
        public event Action MenuRequested;
        public event Action RepeatRequested;
        public event Action Clicked;

        bool confirmRestart;
        bool confirmMenu;

        public bool IsOpen { get { return root != null && root.activeSelf; } }

        void Awake()
        {
            Wire(resumeButton, () => { if (ResumeRequested != null) ResumeRequested(); });
            Wire(restartButton, OnRestart);
            Wire(menuButton, OnMenu);
            Wire(vignetteButton, () => options.ToggleVignette());
            Wire(snapButton, () => options.ToggleSnapAngle());
            Wire(speedButton, () => options.CycleSpeed());
            Wire(handButton, () => options.CycleStrikeHand());
            Wire(hapticsButton, () => options.ToggleHaptics());
            Wire(soundButton, () => options.ToggleSound());
            Wire(heightButton, () => options.ToggleSeated());
            Wire(punchButton, () => options.ToggleEasyPunch());
            Wire(repeatButton, () => { if (RepeatRequested != null) RepeatRequested(); });
            if (root != null) root.SetActive(false);
        }

        void Wire(Button b, Action a)
        {
            if (b == null) return;
            b.onClick.AddListener(() =>
            {
                if (!IsOpen) return;
                if (Clicked != null) Clicked();
                a();
                Refresh();
            });
        }

        void OnRestart()
        {
            if (!confirmRestart) { confirmRestart = true; return; }
            confirmRestart = false;
            if (RestartRequested != null) RestartRequested();
        }

        void OnMenu()
        {
            if (!confirmMenu) { confirmMenu = true; return; }
            confirmMenu = false;
            if (MenuRequested != null) MenuRequested();
        }

        public void Show()
        {
            confirmRestart = false;
            confirmMenu = false;
            if (root != null) root.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        static void Label(Button b, string text)
        {
            if (b == null) return;
            var t = b.GetComponentInChildren<TMP_Text>(true);
            if (t != null) t.text = text;
        }

        void Refresh()
        {
            if (restartLabel != null) restartLabel.text = confirmRestart ? "Confirm restart level?" : "Restart level";
            Label(menuButton, confirmMenu ? "Confirm start over?" : "Start over");
            if (options == null) return;
            Label(vignetteButton, options.Describe("vignette"));
            Label(snapButton, options.Describe("snap"));
            Label(speedButton, options.Describe("speed"));
            Label(handButton, options.Describe("hand"));
            Label(hapticsButton, options.Describe("haptics"));
            Label(soundButton, options.Describe("sound"));
            Label(heightButton, options.Describe("height"));
            Label(punchButton, options.Describe("punch"));
        }
    }
}
