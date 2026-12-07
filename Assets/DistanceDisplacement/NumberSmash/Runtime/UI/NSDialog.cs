using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Central world-space modal (intro, instructions, multiplier picker, evidence, results, choice questions). Selected with the
    /// controller ray + trigger. Each Show resolves exactly once; repeat clicks are ignored.
    /// </summary>
    public sealed class NSDialog : MonoBehaviour
    {
        public GameObject root;
        public TMP_Text titleText;
        public TMP_Text bodyText;
        public Image accentBar;
        public Button[] buttons;
        public TMP_Text[] buttonLabels;

        Action<int> callback;
        bool open;

        /// <summary>Clicks are ignored while this returns false (e.g. paused).</summary>
        public Func<bool> InputGate;
        public event Action Clicked;

        public bool IsOpen { get { return open; } }

        Vector2[] restSize;
        Vector2[] restPos;
        ColorBlock restColors;
        float restFontMax;
        bool emphasized;
        static readonly Color PrimaryGreen = new Color(0.16f, 0.55f, 0.36f, 1f);
        static readonly Color PrimaryHover = new Color(0.24f, 0.72f, 0.46f, 1f);

        void Awake()
        {
            if (buttons == null) return;
            restSize = new Vector2[buttons.Length];
            restPos = new Vector2[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                var rt = (RectTransform)buttons[i].transform;
                restSize[i] = rt.sizeDelta;
                restPos[i] = rt.anchoredPosition;
            }
            if (buttons.Length > 0 && buttons[0] != null) restColors = buttons[0].colors;
            if (buttonLabels != null && buttonLabels.Length > 0 && buttonLabels[0] != null) restFontMax = buttonLabels[0].fontSizeMax;
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                if (buttons[i] != null) buttons[i].onClick.AddListener(() => Click(index));
            }
            if (!open && root != null) root.SetActive(false);
        }

        public void Show(string title, string body, string[] options, Action<int> onChoice, Color accent)
        {
            Show(title, body, options, onChoice, accent, false);
        }

        /// <summary>With emphasizeFirst the first option becomes a large green primary button (e.g. START LEVEL 1).</summary>
        public void Show(string title, string body, string[] options, Action<int> onChoice, Color accent, bool emphasizeFirst)
        {
            SetEmphasis(emphasizeFirst);
            callback = onChoice;
            open = true;
            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;
            if (accentBar != null) accentBar.color = accent;
            for (int i = 0; buttons != null && i < buttons.Length; i++)
            {
                bool used = options != null && i < options.Length;
                if (buttons[i] != null)
                {
                    buttons[i].gameObject.SetActive(used);
                    buttons[i].interactable = used;
                }
                if (used && buttonLabels != null && i < buttonLabels.Length && buttonLabels[i] != null) buttonLabels[i].text = options[i];
            }
            if (root != null) root.SetActive(true);
        }

        void SetEmphasis(bool on)
        {
            if (buttons == null || buttons.Length == 0 || buttons[0] == null || restSize == null) return;
            if (on == emphasized) return;
            emphasized = on;
            const float extraHeight = 44f, extraWidth = 160f;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                var rt = (RectTransform)buttons[i].transform;
                if (i == 0)
                {
                    rt.sizeDelta = on ? restSize[0] + new Vector2(extraWidth, extraHeight) : restSize[0];
                    rt.anchoredPosition = on ? restPos[0] + new Vector2(0f, extraHeight * 0.25f) : restPos[0];
                }
                else rt.anchoredPosition = on ? restPos[i] - new Vector2(0f, extraHeight * 0.75f) : restPos[i];
            }
            var c = restColors;
            if (on) { c.normalColor = PrimaryGreen; c.selectedColor = PrimaryGreen; c.highlightedColor = PrimaryHover; }
            buttons[0].colors = c;
            if (buttonLabels != null && buttonLabels.Length > 0 && buttonLabels[0] != null && restFontMax > 0f)
                buttonLabels[0].fontSizeMax = on ? restFontMax * 1.5f : restFontMax;
        }

        public void Hide()
        {
            open = false;
            callback = null;
            if (root != null) root.SetActive(false);
        }

        void Click(int index)
        {
            if (!open) return;
            if (InputGate != null && !InputGate()) return;
            var cb = callback;
            Hide();
            if (Clicked != null) Clicked();
            if (cb != null) cb(index);
        }
    }
}
