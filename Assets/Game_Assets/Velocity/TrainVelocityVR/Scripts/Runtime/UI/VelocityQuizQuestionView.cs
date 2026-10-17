using System;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Presents one question and manages its own single-choice selection; reveals correctness only when told.</summary>
    public sealed class VelocityQuizQuestionView : MonoBehaviour
    {
        [SerializeField] TMP_Text promptText;
        [SerializeField] VelocityUIButton[] choiceButtons = new VelocityUIButton[3];
        [SerializeField] TMP_Text feedbackText;

        int questionIndex;
        int selected = -1;
        bool locked;
        Action[] handlers;

        public event Action<int, int> AnswerChosen;
        public int Selected => selected;
        public VelocityUIButton Choice(int i) { return choiceButtons[i]; }

        void OnEnable()
        {
            if (handlers == null)
            {
                handlers = new Action[choiceButtons.Length];
                for (int i = 0; i < choiceButtons.Length; i++) { int c = i; handlers[i] = () => Choose(c); }
            }
            for (int i = 0; i < choiceButtons.Length; i++) if (choiceButtons[i] != null) choiceButtons[i].Pressed += handlers[i];
        }

        void OnDisable()
        {
            if (handlers == null) return;
            for (int i = 0; i < choiceButtons.Length; i++) if (choiceButtons[i] != null) choiceButtons[i].Pressed -= handlers[i];
        }

        public void Bind(int index, VelocityQuizQuestion question)
        {
            questionIndex = index;
            locked = false;
            selected = -1;
            if (promptText != null) promptText.text = "<color=#FFD54A>Q" + (index + 1) + ".</color> " + question.prompt;
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                var b = choiceButtons[i];
                if (b == null) continue;
                b.SetLabel(question.ChoiceLabel(i));
                b.SetMark(0);
                b.Selected = false;
                b.Interactable = true;
            }
            if (feedbackText != null) feedbackText.text = string.Empty;
        }

        void Choose(int choice)
        {
            if (locked) return;
            selected = choice;
            for (int i = 0; i < choiceButtons.Length; i++) if (choiceButtons[i] != null) choiceButtons[i].Selected = i == choice;
            AnswerChosen?.Invoke(questionIndex, choice);
        }

        public void Reveal(VelocityQuizQuestion question)
        {
            locked = true;
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                var b = choiceButtons[i];
                if (b == null) continue;
                b.Interactable = false;
                b.SetMark(i == question.correctIndex ? 1 : i == selected ? -1 : 0);
            }
            if (feedbackText != null)
                feedbackText.text = selected == question.correctIndex ? "<color=#5CFF7A>Correct.</color> " + question.explanation : "<color=#FF7A6A>Incorrect.</color> " + question.explanation;
        }
    }
}