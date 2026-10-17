using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Blocking world-space popup with a title, body and up to two buttons.</summary>
    public class UniformModalPanel : MonoBehaviour
    {
        [SerializeField] internal GameObject root;
        [SerializeField] internal TMP_Text titleText;
        [SerializeField] internal TMP_Text bodyText;
        [SerializeField] internal UniformUIButton primaryButton;
        [SerializeField] internal UniformUIButton secondaryButton;

        public event Action PrimaryPressed;
        public event Action SecondaryPressed;

        public bool IsOpen => root != null && root.activeSelf;
        public string Title => titleText != null ? titleText.text : "";
        public string Body => bodyText != null ? bodyText.text : "";
        public UniformUIButton Primary => primaryButton;
        public UniformUIButton Secondary => secondaryButton;

        protected virtual void Awake()
        {
            if (primaryButton != null) primaryButton.Pressed += OnPrimary;
            if (secondaryButton != null) secondaryButton.Pressed += OnSecondary;
        }

        protected virtual void OnDestroy()
        {
            if (primaryButton != null) primaryButton.Pressed -= OnPrimary;
            if (secondaryButton != null) secondaryButton.Pressed -= OnSecondary;
        }

        void OnPrimary() { if (IsOpen) PrimaryPressed?.Invoke(); }
        void OnSecondary() { if (IsOpen) SecondaryPressed?.Invoke(); }

        public void Show(string title, string body, string primary, string secondary = null)
        {
            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;
            if (primaryButton != null)
            {
                primaryButton.SetVisible(!string.IsNullOrEmpty(primary));
                primaryButton.SetLabel(primary);
                primaryButton.Interactable = true;
            }
            if (secondaryButton != null)
            {
                secondaryButton.SetVisible(!string.IsNullOrEmpty(secondary));
                secondaryButton.SetLabel(secondary ?? "");
                secondaryButton.Interactable = true;
            }
            if (root != null) root.SetActive(true);
        }

        public void SetBody(string body) { if (bodyText != null) bodyText.text = body; }

        public void SetButtonsInteractable(bool value)
        {
            if (primaryButton != null) primaryButton.Interactable = value;
            if (secondaryButton != null) secondaryButton.Interactable = value;
        }

        public void Hide() { if (root != null) root.SetActive(false); }

        /// <summary>Keyboard ENTER / XR A presses the primary button of an open popup.</summary>
        public bool TryPressPrimary()
        {
            if (!IsOpen || primaryButton == null || !primaryButton.gameObject.activeInHierarchy || !primaryButton.Interactable) return false;
            primaryButton.Press();
            return true;
        }
    }
}