using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Pause card with a RESUME button (Escape / left menu also resumes).</summary>
    public sealed class VelocityPausePanel : MonoBehaviour
    {
        [SerializeField] GameObject panelRoot;
        [SerializeField] VelocityUIButton resumeButton;
        [SerializeField] VelocityGameFlowController flow;

        public bool Visible => panelRoot != null && panelRoot.activeSelf;

        void OnEnable() { if (resumeButton != null) resumeButton.Pressed += OnResume; }
        void OnDisable() { if (resumeButton != null) resumeButton.Pressed -= OnResume; }
        void OnResume() { if (flow != null) flow.RequestPauseToggle(); }

        public void Show() { if (panelRoot != null) panelRoot.SetActive(true); }
        public void Hide() { if (panelRoot != null) panelRoot.SetActive(false); }
    }
}