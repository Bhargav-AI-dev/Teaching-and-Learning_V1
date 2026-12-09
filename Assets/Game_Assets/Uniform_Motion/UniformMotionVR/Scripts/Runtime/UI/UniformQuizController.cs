using System;
using TeachingAndLearning.StudentData;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Exactly three concept questions (picked per check by <see cref="UniformQuizBank"/>); SUBMIT ANSWERS is enabled only when all are answered and submits once.</summary>
    public sealed class UniformQuizController : MonoBehaviour
    {
        [SerializeField] internal GameObject root;
        [SerializeField] internal UniformQuizQuestionView[] views = new UniformQuizQuestionView[3];
        [SerializeField] internal UniformQuizQuestion[] questions = new UniformQuizQuestion[3];
        [SerializeField] internal UniformUIButton submitButton;
        [SerializeField] internal UniformUIButton continueButton;
        [SerializeField] internal TMP_Text resultText;

        UniformQuizQuestion[] shown;   // this check's questions (null: the scene's standard ones)
        bool submitted;
        bool askingSure;
        int focus;

        /// <summary>study.json askConfidence: the first SUBMIT asks how sure the student is of each answer; the
        /// second submits.</summary>
        [NonSerialized] public bool askConfidence;
        /// <summary>Question i's confidence (1..3) was picked or changed, for the session log.</summary>
        public event Action<int, int> ConfidenceChosen;

        public event Action<int> Submitted;
        public event Action ContinuePressed;
        /// <summary>Question i's answer was picked or changed, for the session log.</summary>
        public event Action<int> AnswerChanged;

        public bool IsOpen => root != null && root.activeSelf;
        public bool HasSubmitted => submitted;
        public UniformQuizQuestionView View(int i) { return views[i]; }
        public UniformQuizQuestion[] Questions => shown ?? questions;
        /// <summary>The scene's standard question of each slot.</summary>
        public UniformQuizQuestion[] Standard => questions;

        /// <summary>The questions the next <see cref="Begin"/> shows, one per slot (null: the standard ones).</summary>
        public void Use(UniformQuizQuestion[] picked) { shown = picked; }
        public bool SubmitEnabled => submitButton != null && submitButton.Interactable;
        public int Focus => focus;

        void Awake()
        {
            for (int i = 0; i < views.Length; i++) if (views[i] != null) { views[i].Changed += OnChanged; views[i].ConfidenceChanged += OnConfidence; }
            if (submitButton != null) submitButton.Pressed += () => Submit();
            if (continueButton != null) continueButton.Pressed += () => { if (submitted) ContinuePressed?.Invoke(); };
        }

        public void Begin(System.Random rng)
        {
            submitted = false;
            askingSure = false;
            var qs = Questions;
            for (int i = 0; i < views.Length; i++) views[i].Bind(i + 1, qs[i] != null ? qs[i] : questions[i], rng);
            focus = 0;
            UpdateFocus();
            if (submitButton != null) { submitButton.SetVisible(true); submitButton.Interactable = false; }
            if (continueButton != null) continueButton.SetVisible(false);
            if (resultText != null) resultText.text = "Answer all three questions, then press SUBMIT ANSWERS.";
            if (root != null) root.SetActive(true);
        }

        public bool AllAnswered
        {
            get { for (int i = 0; i < views.Length; i++) if (!views[i].Answered) return false; return true; }
        }

        void OnChanged(UniformQuizQuestionView v)
        {
            if (submitted) return;
            for (int i = 0; i < views.Length; i++) if (views[i] == v) AnswerChanged?.Invoke(i);
            if (submitButton != null) submitButton.Interactable = AllAnswered;
            for (int i = 0; i < views.Length; i++) if (views[i] == v && i == focus) { AdvanceFocus(); break; }
        }

        void OnConfidence(UniformQuizQuestionView v)
        {
            if (submitted || !askingSure) return;
            for (int i = 0; i < views.Length; i++) if (views[i] == v) ConfidenceChosen?.Invoke(i, v.Confidence);
            if (submitButton != null) submitButton.Interactable = AllSure;
            if (views[focus] == v) AdvanceFocus();
        }

        bool AllSure { get { for (int i = 0; i < views.Length; i++) if (views[i].Confidence < 0) return false; return true; } }

        void AdvanceFocus()
        {
            for (int k = 1; k <= views.Length; k++)
            {
                int i = (focus + k) % views.Length;
                if (askingSure ? views[i].Confidence < 0 : !views[i].Answered) { focus = i; UpdateFocus(); return; }
            }
            UpdateFocus();
        }

        void UpdateFocus() { for (int i = 0; i < views.Length; i++) views[i].SetFocus(!submitted && i == focus); }

        /// <summary>Keyboard 1-3 answer the focused question.</summary>
        public void AnswerFocused(int displayIndex) { if (!submitted) views[focus].Select(displayIndex); }

        public void MoveFocus(int direction)
        {
            focus = (focus + direction + views.Length) % views.Length;
            UpdateFocus();
        }

        public bool Submit()
        {
            if (submitted || !AllAnswered) return false;
            if (askConfidence && !askingSure)
            {
                askingSure = true;
                for (int i = 0; i < views.Length; i++) views[i].AskConfidence();
                focus = 0;
                UpdateFocus();
                if (submitButton != null) submitButton.Interactable = false;
                if (resultText != null) resultText.text = "How sure are you of each answer? Then press SUBMIT ANSWERS.";
                return false;
            }
            if (askingSure && !AllSure) return false;
            askingSure = false;
            for (int i = 0; i < views.Length; i++) views[i].EndConfidence();
            submitted = true;
            int score = 0;
            for (int i = 0; i < views.Length; i++) { if (views[i].IsCorrect) score++; views[i].Reveal(); }
            UpdateFocus();
            if (submitButton != null) submitButton.SetVisible(false);
            if (continueButton != null) { continueButton.SetVisible(true); continueButton.Interactable = true; }
            Submitted?.Invoke(score);
            return true;
        }

        public void SetResult(string text, string continueLabel)
        {
            if (resultText != null) resultText.text = text;
            if (continueButton != null) continueButton.SetLabel(continueLabel);
        }

        public bool TryContinue()
        {
            if (!submitted || continueButton == null || !continueButton.Interactable) return false;
            continueButton.Press();
            return true;
        }

        public void Hide() { if (root != null) root.SetActive(false); }
    }
}