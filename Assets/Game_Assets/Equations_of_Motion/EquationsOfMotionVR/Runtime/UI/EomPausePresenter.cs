using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Pause + comfort menu. Opens in front of the current view; scored input is blocked by the router while it is open.</summary>
    public sealed class EomPausePresenter : MonoBehaviour
    {
        public GameObject root;
        public Transform viewCamera;
        public float distance = 1.3f;
        public EomPressButton resumeButton;
        public EomPressButton recenterButton;
        public EomPressButton recoverButton;
        public EomPressButton restartButton;
        public EomPressButton creditsButton;
        public EomPressButton[] optionButtons = new EomPressButton[0];
        public string[] optionIds = new string[0];
        public EomComfortSettings comfort;
        public TMP_Text credits;

        public bool Visible { get { return root != null && root.activeSelf; } }

        public void Wire()
        {
            for (int i = 0; i < optionButtons.Length && i < optionIds.Length; i++)
            {
                string id = optionIds[i];
                if (optionButtons[i] != null) optionButtons[i].Pressed += b => { if (comfort != null) comfort.Toggle(id); RefreshLabels(); };
            }
            if (creditsButton != null) creditsButton.Pressed += b => { if (credits != null) credits.gameObject.SetActive(!credits.gameObject.activeSelf); };
        }

        public void RefreshLabels()
        {
            for (int i = 0; i < optionButtons.Length && i < optionIds.Length; i++)
                if (optionButtons[i] != null && comfort != null) optionButtons[i].SetLabel(comfort.Describe(optionIds[i]));
        }

        public void SetVisible(bool on)
        {
            if (root == null) return;
            if (on && viewCamera != null)
            {
                var fwd = viewCamera.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                fwd.Normalize();
                root.transform.SetPositionAndRotation(viewCamera.position + fwd * distance + Vector3.down * 0.1f, Quaternion.LookRotation(fwd, Vector3.up));
            }
            RefreshLabels();
            if (credits != null) credits.gameObject.SetActive(false);
            root.SetActive(on);
        }

        public List<string> Options() { return new List<string>(optionIds); }
    }
}