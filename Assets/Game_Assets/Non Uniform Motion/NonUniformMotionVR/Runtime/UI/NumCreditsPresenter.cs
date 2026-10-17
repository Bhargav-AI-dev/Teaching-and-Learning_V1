using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>In-game credits for the two CC BY 4.0 models (text written by the GLB importer from embedded metadata).</summary>
    public sealed class NumCreditsPresenter : MonoBehaviour
    {
        public GameObject panel;
        public TMP_Text body;
        public NumWorldButton closeButton;
        [TextArea(4, 12)] public string attribution = "";

        public bool Visible => panel != null && panel.activeSelf;

        void Awake() { if (closeButton != null) closeButton.Pressed += Hide; }

        public void Show()
        {
            if (body != null) body.text = attribution;
            if (panel != null) panel.SetActive(true);
        }

        public void Hide() { if (panel != null) panel.SetActive(false); }
        public void Toggle() { if (Visible) Hide(); else Show(); }
    }
}