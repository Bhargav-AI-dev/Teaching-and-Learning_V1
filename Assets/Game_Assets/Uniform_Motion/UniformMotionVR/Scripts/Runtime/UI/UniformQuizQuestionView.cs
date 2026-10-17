using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>One question's prompt and three answer buttons (shown in a shuffled order).</summary>
    public sealed class UniformQuizQuestionView : MonoBehaviour
    {
        [SerializeField] internal TMP_Text promptText;
        [SerializeField] internal UniformUIButton[] optionButtons = new UniformUIButton[3];
        [SerializeField] internal TMP_Text focusMarker;

        UniformQuizQuestion question;
        readonly int[] order = { 0, 1, 2 };
        int selectedDisplay = -1;
        bool locked;

        public event Action<UniformQuizQuestionView> Changed;

        public bool Answered => selectedDisplay >= 0;
        public int SelectedOriginal => selectedDisplay >= 0 ? order[selectedDisplay] : -1;
        public bool IsCorrect => question != null && SelectedOriginal == question.correctIndex;
        public UniformQuizQuestion Question => question;
        public int DisplayIndexOf(int original) { for (int i = 0; i < order.Length; i++) if (order[i] == original) return i; return -1; }

        void Awake()
        {
            for (int i = 0; i < optionButtons.Length; i++)
            {
                int index = i;
                if (optionButtons[i] != null) optionButtons[i].Pressed += () => Select(index);
            }
        }

        public void Bind(int number, UniformQuizQuestion q, System.Random rng)
        {
            question = q;
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = order.Length - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = order[i]; order[i] = order[j]; order[j] = t; }
            selectedDisplay = -1;
            locked = false;
            if (promptText != null) promptText.text = "<b>Q" + number + ".</b> " + q.prompt;
            string[] letters = { "A", "B", "C" };
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] == null) continue;
                optionButtons[i].SetLabel(letters[i] + ".  " + q.options[order[i]]);
                optionButtons[i].Selected = false;
                optionButtons[i].SetMark(0);
                optionButtons[i].Interactable = true;
            }
            SetFocus(false);
        }

        public void Select(int displayIndex)
        {
            if (locked || displayIndex < 0 || displayIndex >= optionButtons.Length) return;
            selectedDisplay = displayIndex;
            for (int i = 0; i < optionButtons.Length; i++) if (optionButtons[i] != null) optionButtons[i].Selected = i == displayIndex;
            Changed?.Invoke(this);
        }

        public void SetFocus(bool focused) { if (focusMarker != null) focusMarker.gameObject.SetActive(focused); }

        /// <summary>After submission only: marks the chosen answer and the correct one.</summary>
        public void Reveal()
        {
            locked = true;
            int correctDisplay = DisplayIndexOf(question.correctIndex);
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] == null) continue;
                optionButtons[i].Interactable = false;
                optionButtons[i].SetMark(i == correctDisplay ? 1 : i == selectedDisplay ? -1 : 0);
            }
        }
    }
}