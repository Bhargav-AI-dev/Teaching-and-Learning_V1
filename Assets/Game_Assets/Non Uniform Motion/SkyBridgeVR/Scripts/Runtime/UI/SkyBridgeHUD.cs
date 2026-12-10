using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// The persistent minimal HUD: lesson header, level and targets, repairs done, motion time and distance (from the
    /// motion clock and model only), status (e.g. "Paused for repair"), hearts, repair progress markers, a short
    /// toast line and the always-visible Pause button. It never shows a future answer.
    /// </summary>
    public sealed class SkyBridgeHUD : SkyBridgePanel
    {
        public TMP_Text header;
        public TMP_Text levelLine;
        public TMP_Text motionLine;
        public TMP_Text status;
        public TMP_Text toast;
        public SkyBridgeLifeView lives;
        public Image[] progressMarkers = new Image[6];
        public SkyBridgeButtonLabel pauseButton;

        float toastUntil;
        string lastLevel, lastMotion;

        public event Action PausePressed;

        void Awake()
        {
            if (pauseButton != null) pauseButton.button.onClick.AddListener(() => PausePressed?.Invoke());
            if (toast != null) toast.text = "";
        }

        public void Show() => Open();

        public void SetLevel(int number, string title, double distance, double time, int fixesDone, int fixCount)
        {
            string s = "LEVEL " + number + "  " + title.ToUpperInvariant() + "     Target: " + SkyBridgeMath.Format(distance) + " m / " +
                       SkyBridgeMath.Format(time) + " s     Fixes: " + fixesDone + "/" + fixCount;
            if (s != lastLevel) { lastLevel = s; Set(levelLine, s); }
            for (int i = 0; i < progressMarkers.Length; i++)
            {
                var m = progressMarkers[i];
                if (m == null) continue;
                bool used = i < fixCount;
                if (m.gameObject.activeSelf != used) m.gameObject.SetActive(used);
                if (used) m.color = i < fixesDone ? SkyBridgeTheme.Gold : SkyBridgeTheme.HeartLocked;
            }
        }

        public void SetMotion(double motionTime, double totalTime, double distance, double totalDistance)
        {
            string s = "Motion time: " + motionTime.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " / " + SkyBridgeMath.Format(totalTime) +
                       " s     Distance: " + SkyBridgeMath.Format(distance) + " / " + SkyBridgeMath.Format(totalDistance) + " m";
            if (s != lastMotion) { lastMotion = s; Set(motionLine, s); }
        }

        public void SetStatus(string text, Color color)
        {
            Set(status, text);
            if (status != null) status.color = color;
        }

        public void Toast(string text, float seconds, Color color)
        {
            if (toast == null) return;
            toast.text = text;
            toast.color = color;
            toastUntil = Time.unscaledTime + seconds;
        }

        void Update()
        {
            if (toast != null && toast.text.Length > 0 && Time.unscaledTime > toastUntil) toast.text = "";
        }
    }
}
