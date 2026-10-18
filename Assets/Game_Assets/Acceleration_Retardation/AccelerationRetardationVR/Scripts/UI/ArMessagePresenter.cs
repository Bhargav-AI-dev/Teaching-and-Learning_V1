using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>One result panel for the plain-language outcomes: level complete, missed, rescued, rocket lost and TOPIC COMPLETE.</summary>
    public sealed class ArMessagePresenter : ArPanelBase
    {
        public TMP_Text title;
        public TMP_Text body;
        public TMP_Text footer;
        public ArPushButtonInteractable primaryButton;
        public Color goodColor = new Color(0.22f, 0.89f, 0.42f);
        public Color warnColor = new Color(1f, 0.54f, 0.16f);
        public Color badColor = new Color(1f, 0.29f, 0.23f);

        public event Action PrimaryPressed;
        public string CurrentTitle { get { return title != null ? title.text : string.Empty; } }
        public string CurrentBody { get { return body != null ? body.text : string.Empty; } }

        void Awake()
        {
            if (primaryButton != null) primaryButton.Pressed += b => { if (PrimaryPressed != null) PrimaryPressed(); };
        }

        public enum Tone { Good, Warn, Bad }

        public void ShowMessage(string heading, string text, string foot, string buttonLabel, Tone tone)
        {
            Show();
            title.text = heading;
            title.color = tone == Tone.Good ? goodColor : (tone == Tone.Warn ? warnColor : badColor);
            body.text = text;
            footer.text = foot;
            primaryButton.SetLabel(buttonLabel);
            primaryButton.SetInteractable(true);
        }
    }
}