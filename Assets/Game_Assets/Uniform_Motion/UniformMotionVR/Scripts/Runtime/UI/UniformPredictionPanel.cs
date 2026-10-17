using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Prediction controls: travel-time choices (Level 1) or marker read-out with nudge buttons
    /// (Levels 2 and 3), plus CONFIRM and progressive HINT.</summary>
    public sealed class UniformPredictionPanel : MonoBehaviour
    {
        [SerializeField] internal GameObject root;
        [SerializeField] internal TMP_Text promptText;
        [SerializeField] internal UniformUIButton[] optionButtons = new UniformUIButton[4];
        [SerializeField] internal GameObject markerRow;
        [SerializeField] internal TMP_Text markerReadout;
        [SerializeField] internal UniformUIButton nudgeLeft;
        [SerializeField] internal UniformUIButton nudgeRight;
        [SerializeField] internal UniformUIButton confirmButton;
        [SerializeField] internal UniformUIButton hintButton;
        [SerializeField] internal TMP_Text hintText;

        public event Action<int> OptionPressed;
        public event Action<int> NudgePressed;
        public event Action ConfirmPressed;
        public event Action HintPressed;

        public bool IsVisible => root != null && root.activeSelf;
        public string Prompt => promptText != null ? promptText.text : "";
        public string Hint => hintText != null ? hintText.text : "";
        public UniformUIButton Option(int i) { return optionButtons[i]; }
        public UniformUIButton Confirm => confirmButton;

        void Awake()
        {
            for (int i = 0; i < optionButtons.Length; i++)
            {
                int index = i;
                if (optionButtons[i] != null) optionButtons[i].Pressed += () => OptionPressed?.Invoke(index);
            }
            if (nudgeLeft != null) nudgeLeft.Pressed += () => NudgePressed?.Invoke(-1);
            if (nudgeRight != null) nudgeRight.Pressed += () => NudgePressed?.Invoke(1);
            if (confirmButton != null) confirmButton.Pressed += () => ConfirmPressed?.Invoke();
            if (hintButton != null) hintButton.Pressed += () => HintPressed?.Invoke();
        }

        public void ShowTimeChoices(string prompt, string[] labels)
        {
            if (root != null) root.SetActive(true);
            if (promptText != null) promptText.text = prompt;
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] == null) continue;
                bool on = i < labels.Length;
                optionButtons[i].SetVisible(on);
                if (on) { optionButtons[i].SetLabel((i + 1) + ")  " + labels[i]); optionButtons[i].Selected = false; optionButtons[i].Interactable = true; optionButtons[i].SetMark(0); }
            }
            if (markerRow != null) markerRow.SetActive(false);
            SetHint("");
            SetConfirm(false, "CONFIRM");
        }

        public void ShowMarker(string prompt)
        {
            if (root != null) root.SetActive(true);
            if (promptText != null) promptText.text = prompt;
            for (int i = 0; i < optionButtons.Length; i++) if (optionButtons[i] != null) optionButtons[i].SetVisible(false);
            if (markerRow != null) markerRow.SetActive(true);
            SetMarkerReadout("Marker: \u2014");
            SetHint("");
            SetConfirm(false, "CONFIRM");
        }

        public void SetSelected(int index) { for (int i = 0; i < optionButtons.Length; i++) if (optionButtons[i] != null) optionButtons[i].Selected = i == index; }
        public void SetMarkerReadout(string text) { if (markerReadout != null) markerReadout.text = text; }
        public void SetHint(string text) { if (hintText != null) hintText.text = text; }

        public void SetConfirm(bool enabled, string label)
        {
            if (confirmButton == null) return;
            confirmButton.SetLabel(label);
            confirmButton.Interactable = enabled;
        }

        public void Lock()
        {
            for (int i = 0; i < optionButtons.Length; i++) if (optionButtons[i] != null) optionButtons[i].Interactable = false;
            if (nudgeLeft != null) nudgeLeft.Interactable = false;
            if (nudgeRight != null) nudgeRight.Interactable = false;
            if (hintButton != null) hintButton.Interactable = false;
        }

        public void Unlock()
        {
            for (int i = 0; i < optionButtons.Length; i++) if (optionButtons[i] != null) optionButtons[i].Interactable = true;
            if (nudgeLeft != null) nudgeLeft.Interactable = true;
            if (nudgeRight != null) nudgeRight.Interactable = true;
            if (hintButton != null) hintButton.Interactable = true;
        }

        public void Hide() { if (root != null) root.SetActive(false); }
    }
}