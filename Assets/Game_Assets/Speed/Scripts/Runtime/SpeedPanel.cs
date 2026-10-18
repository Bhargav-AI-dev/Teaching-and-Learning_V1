// SpeedPanel: the CONVEYOR SPEED bar (five buttons + "m/s"), the pedestal speed keys that duplicate it, the live readout
// "Selected belt speed 0.6 m/s - Time to travel 2 m 3.33 s" (2 / v), the "? m/s" challenge mode and the lock state.
using System;
using TMPro;
using UnityEngine;

namespace SpeedParcelSort
{
    public class SpeedPanel : MonoBehaviour
    {
        public SpeedButton[] buttons;
        public PedestalButton[] pedestalKeys;
        public TMP_Text readout;
        public PressableButton testButton;
        public event Action<float> SpeedPressed;

        public float Selected { get; private set; } = 0.2f;
        public bool Unknown { get; private set; }
        public bool Locked { get; private set; }

        void Awake()
        {
            if (buttons != null)
                foreach (var b in buttons) { var bb = b; if (bb) bb.onPress.AddListener(() => Raise(bb.speed)); }
            if (pedestalKeys != null)
                foreach (var k in pedestalKeys) { var kk = k; if (kk) kk.onPress.AddListener(() => Raise(kk.speedValue)); }
        }

        void Raise(float v) { if (SpeedPressed != null) SpeedPressed(v); }

        /// <summary>Press the button for speed index 0..4 (keyboard 1-5). Goes through the same press path.</summary>
        public void PressIndex(int i)
        {
            if (buttons == null || i < 0 || i >= buttons.Length || !buttons[i]) return;
            buttons[i].Press(1);
        }

        /// <summary>Relabels the five buttons (and pedestal keys) for a level: label numbers and their speeds in m/s.</summary>
        public void Configure(int[] labels, double[] speeds)
        {
            for (int i = 0; i < 5; i++)
            {
                if (buttons != null && i < buttons.Length && buttons[i]) { buttons[i].speed = (float)speeds[i]; buttons[i].SetLabel(labels[i].ToString()); }
                if (pedestalKeys != null && i < pedestalKeys.Length && pedestalKeys[i]) { pedestalKeys[i].speedValue = (float)speeds[i]; pedestalKeys[i].SetLabel(labels[i].ToString()); }
            }
        }

        public void Show(float v, bool unknown, bool locked)
        {
            Selected = v; Unknown = unknown; Locked = locked;
            if (buttons != null)
                foreach (var b in buttons)
                {
                    if (!b) continue;
                    b.SetSelected(!unknown && Mathf.Abs(b.speed - v) < 1e-3f);
                    b.SetLocked(locked);
                }
            if (pedestalKeys != null)
                foreach (var k in pedestalKeys)
                {
                    if (!k) continue;
                    k.SetSelected(!unknown && Mathf.Abs(k.speedValue - v) < 1e-3f);
                    k.SetLocked(locked);
                }
            if (readout)
            {
                if (unknown) readout.text = "Selected belt speed  <b>? m/s</b>   \u2022   Time to travel 2 m  <b>measure it!</b>";
                else readout.text = "Belt speed  <b>" + Mathf.RoundToInt(v * 10f) + " = " + SpeedMath.Mps(v) + " m/s</b>   \u2022   Time to travel 2 m  <b>" + SpeedMath.Sec(SpeedMath.TravelTime(2, v)) + " s</b>";
            }
        }

        public void SetTestVisible(bool on, bool glowOn)
        {
            if (!testButton) return;
            testButton.gameObject.SetActive(on);
            testButton.glow = glowOn;
        }

        public void SetPedestalKeysVisible(bool on)
        {
            if (pedestalKeys == null) return;
            foreach (var k in pedestalKeys) if (k) k.gameObject.SetActive(on);
        }
    }
}