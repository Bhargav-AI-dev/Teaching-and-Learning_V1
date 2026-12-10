using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>A title, a body and up to two actions: intro, cross prompt, worked example, topic complete.</summary>
    public sealed class SkyBridgeMessageView : SkyBridgePanel
    {
        public TMP_Text title;
        public TMP_Text body;
        public SkyBridgeButtonLabel primary;
        public SkyBridgeButtonLabel secondary;

        public event Action PrimaryPressed;
        public event Action SecondaryPressed;

        void Awake()
        {
            if (primary != null) primary.button.onClick.AddListener(() => PrimaryPressed?.Invoke());
            if (secondary != null) secondary.button.onClick.AddListener(() => SecondaryPressed?.Invoke());
        }

        public void Show(string heading, string text, string primaryLabel, string secondaryLabel = null)
        {
            Set(title, heading);
            Set(body, text);
            if (primary != null) { primary.SetVisible(!string.IsNullOrEmpty(primaryLabel)); primary.SetText(primaryLabel); primary.SetInteractable(true); }
            if (secondary != null) { secondary.SetVisible(!string.IsNullOrEmpty(secondaryLabel)); secondary.SetText(secondaryLabel); secondary.SetInteractable(true); }
            Open();
        }
    }
}
