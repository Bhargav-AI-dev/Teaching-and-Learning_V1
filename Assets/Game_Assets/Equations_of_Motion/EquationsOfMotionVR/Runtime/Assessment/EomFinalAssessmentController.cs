using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Exactly three questions (one per equation family), one at a time, shuffled choices, answers revealed only at the end.</summary>
    public sealed class EomFinalAssessmentController : MonoBehaviour
    {
        public EomGameConfig config;
        public EomAssessmentPresenter presenter;
        public EomVariantSelector selector;
        public EomInputRouter router;
        public EomProceduralAudio audioFx;

        public bool Active { get; private set; }
        public int Index { get; private set; }
        public int Correct { get; private set; }
        public List<EomQuestionDefinition> Questions { get; private set; }
        public int[] DisplayOrder { get; private set; }
        public readonly List<bool> Answers = new List<bool>();
        public event Action<int> Finished;
        int round;
        bool wired;

        void Awake() { Wire(); }

        public void Wire()
        {
            if (wired || presenter == null) return;
            wired = true;
            for (int i = 0; i < presenter.choiceButtons.Length; i++)
            {
                int k = i;
                if (presenter.choiceButtons[i] != null) presenter.choiceButtons[i].Pressed += b => Choose(k);
            }
        }

        public void Begin(int assessmentRound)
        {
            Wire();
            config.EnsureContent();
            round = assessmentRound;
            var history = selector != null ? selector.History : new EomVariantHistory();
            Questions = new EomQuestionBank(config.questions, history).Draw(assessmentRound);
            Index = 0; Correct = 0; Answers.Clear();
            Active = true;
            Show();
        }

        public static int[] Shuffle(int n, int seed)
        {
            var rng = new System.Random(seed);
            var a = new int[n];
            for (int i = 0; i < n; i++) a[i] = i;
            for (int i = n - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = a[i]; a[i] = a[j]; a[j] = t; }
            return a;
        }

        void Show()
        {
            var q = Questions[Index];
            DisplayOrder = Shuffle(q.choices.Length, unchecked((config != null ? config.seed : 9) * 131 + round * 17 + Index * 7 + 3));
            var shown = new string[q.choices.Length];
            for (int i = 0; i < shown.Length; i++) shown[i] = q.choices[DisplayOrder[i]];
            if (presenter != null) presenter.ShowQuestion(Index, Questions.Count, q.prompt, shown);
        }

        /// <summary>Records the displayed choice. Returns false when not accepting answers.</summary>
        public bool Choose(int displayIndex)
        {
            if (!Active || (router != null && router.Paused)) return false;
            var q = Questions[Index];
            if (displayIndex < 0 || displayIndex >= q.choices.Length) return false;
            bool ok = DisplayOrder[displayIndex] == q.correctIndex;
            Answers.Add(ok);
            if (ok) Correct++;
            if (audioFx != null) audioFx.Play(EomSound.Click);
            Index++;
            if (Index < Questions.Count) { Show(); return true; }
            Active = false;
            if (Finished != null) Finished(Correct);
            return true;
        }

        public string Summary()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < Questions.Count && i < Answers.Count; i++)
                sb.Append(Answers[i] ? "Correct  " : "Review   ").Append("Q").Append(i + 1).Append(": ").Append(Questions[i].explanation).Append('\n');
            return sb.ToString();
        }
    }
}