// TimerBoard: Level 1 stopwatch (A -> B timing, "2 m in 3.33 s -> 0.6 m/s") and the Level 2/3 countdown that turns
// red and pulses in the last 10 s.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpeedParcelSort
{
    public class TimerBoard : MonoBehaviour
    {
        public TMP_Text title, value, sub;
        public Graphic outline;
        public Color normal = Color.white;
        public Color warn = new Color(1f, 0.25f, 0.25f);
        bool pulse;

        public void Stopwatch(double seconds, string subtitle)
        {
            pulse = false;
            if (title) title.text = "STOPWATCH";
            if (value) { value.text = seconds.ToString("00.00", System.Globalization.CultureInfo.InvariantCulture) + " s"; value.color = normal; value.transform.localScale = Vector3.one; }
            if (sub) sub.text = subtitle;
        }

        public void Countdown(double secondsLeft, string subtitle)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt((float)secondsLeft));
            if (title) title.text = "TIME LEFT";
            if (value) value.text = (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
            pulse = secondsLeft <= 10.0 && secondsLeft > 0;
            if (!pulse && value) { value.color = normal; value.transform.localScale = Vector3.one; }
            if (sub) sub.text = subtitle;
        }

        public void Message(string t, string v, string s)
        {
            pulse = false;
            if (title) title.text = t;
            if (value) { value.text = v; value.color = normal; value.transform.localScale = Vector3.one; }
            if (sub) sub.text = s;
        }

        void Update()
        {
            if (!pulse || !value) return;
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);
            value.color = Color.Lerp(warn, Color.white, 0.25f * k);
            value.transform.localScale = Vector3.one * (1f + 0.08f * k);
        }
    }
}