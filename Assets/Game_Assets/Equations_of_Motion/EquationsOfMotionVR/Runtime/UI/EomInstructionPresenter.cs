using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Introduction / topic-complete panel with a primary button and an optional restart button.</summary>
    public sealed class EomInstructionPresenter : MonoBehaviour
    {
        public GameObject root;
        public TMP_Text heading;
        public TMP_Text body;
        public EomPressButton primaryButton;
        public EomPressButton secondaryButton;

        public bool Visible { get { return root != null && root.activeSelf; } }

        public void Show(string title, string text, string primaryLabel, string secondaryLabel)
        {
            if (root != null) root.SetActive(true);
            if (heading != null) heading.text = title;
            if (body != null) body.text = text;
            if (primaryButton != null) { primaryButton.gameObject.SetActive(!string.IsNullOrEmpty(primaryLabel)); primaryButton.SetLabel(primaryLabel); }
            if (secondaryButton != null) { secondaryButton.gameObject.SetActive(!string.IsNullOrEmpty(secondaryLabel)); secondaryButton.SetLabel(secondaryLabel); }
        }

        public void Hide() { if (root != null) root.SetActive(false); }

        public void PlaceAt(Transform anchor) { if (root != null && anchor != null) root.transform.SetPositionAndRotation(anchor.position, anchor.rotation); root.transform.localScale = anchor.localScale; }
    }
}