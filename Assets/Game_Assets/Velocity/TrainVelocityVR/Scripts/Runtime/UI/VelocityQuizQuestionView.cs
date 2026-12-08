using System;
using TeachingAndLearning.StudentData;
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
        bool askingSure;
        Action[] handlers;

        public event Action<int, int> AnswerChosen;
        /// <summary>While asking "how sure are you?" (AskConfidence): question index and level 1..3.</summary>
        public event Action<int, int> ConfidenceChosen;
        public bool AskingConfidence => askingSure;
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
            askingSure = false;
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
            if (askingSure)
            {
                int level = ConfidenceAsk.Level(choice);
                if (level >= 0) ConfidenceChosen?.Invoke(questionIndex, level);
                return;
            }
            selected = choice;
            for (int i = 0; i < choiceButtons.Length; i++) if (choiceButtons[i] != null) choiceButtons[i].Selected = i == choice;
            AnswerChosen?.Invoke(questionIndex, choice);
        }

        /// <summary>The buttons ask how sure the learner is of the chosen answer (study.json askConfidence).</summary>
        public void AskConfidence()
        {
            askingSure = true;
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                var b = choiceButtons[i];
                if (b == null) continue;
                bool shown = i < ConfidenceAsk.Labels.Length;
                b.gameObject.SetActive(shown);
                if (shown) { b.SetLabel(ConfidenceAsk.Labels[i]); b.Selected = false; }
            }
            if (feedbackText != null) feedbackText.text = ConfidenceAsk.Prompt;
        }

        void EndConfidence(VelocityQuizQuestion question)
        {
            askingSure = false;
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                var b = choiceButtons[i];
                if (b == null) continue;
                b.gameObject.SetActive(true);
                b.SetLabel(question.ChoiceLabel(i));
                b.Selected = i == selected;
            }
        }

        public void Reveal(VelocityQuizQuestion question)
        {
            if (askingSure) EndConfidence(question);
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