using System;
using System.Collections.Generic;
using System.Text;
using TeachingAndLearning.StudentData;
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
        /// <summary>The chosen option of each question as an index into its choices (correctIndex is the right one).</summary>
        public readonly List<int> Chosen = new List<int>();
        /// <summary>Planned question ids for the first final check (one per equation); later checks draw from the bank.</summary>
        [NonSerialized] public List<string> planned;
        public event Action<int> Finished;
        /// <summary>A question appeared / was answered (the chosen original choice index), for the session log.</summary>
        public event Action<EomQuestionDefinition> QuestionShown;
        public event Action<EomQuestionDefinition, int> AnswerChosen;
        /// <summary>study.json askConfidence: after each answer the buttons ask "how sure are you?" (level 1..3).</summary>
        [NonSerialized] public bool askConfidence;
        public event Action<EomQuestionDefinition, int> ConfidenceChosen;
        public bool AskingConfidence { get; private set; }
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
            var bank = new EomQuestionBank(config.questions, history);
            Questions = assessmentRound == 0 && planned != null && planned.Count > 0 ? Planned(bank, history) : null;
            if (Questions == null) Questions = bank.Draw(assessmentRound);
            Index = 0; Correct = 0; Answers.Clear(); Chosen.Clear();
            AskingConfidence = false;
            Active = true;
            Show();
        }

        List<EomQuestionDefinition> Planned(EomQuestionBank bank, EomVariantHistory history)
        {
            var list = new List<EomQuestionDefinition>();
            foreach (var id in planned)
            {
                var q = bank.Find(id);
                if (q == null) return null;
                list.Add(q);
            }
            if (list.Count == 0) return null;
            foreach (var q in list) history.MarkUsed("question-" + q.family, q.id);
            return list;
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
            if (QuestionShown != null) QuestionShown(q);
        }

        /// <summary>Records the displayed choice. Returns false when not accepting answers.</summary>
        public bool Choose(int displayIndex)
        {
            if (!Active || (router != null && router.Paused)) return false;
            var q = Questions[Index];
            if (AskingConfidence)
            {
                int level = ConfidenceAsk.Level(displayIndex);
                if (level < 0) return false;
                AskingConfidence = false;
                if (ConfidenceChosen != null) ConfidenceChosen(q, level);
                if (audioFx != null) audioFx.Play(EomSound.Click);
                return Advance();
            }
            if (displayIndex < 0 || displayIndex >= q.choices.Length) return false;
            bool ok = DisplayOrder[displayIndex] == q.correctIndex;
            Answers.Add(ok);
            Chosen.Add(DisplayOrder[displayIndex]);
            if (AnswerChosen != null) AnswerChosen(q, DisplayOrder[displayIndex]);
            if (ok) Correct++;
            if (audioFx != null) audioFx.Play(EomSound.Click);
            if (askConfidence)
            {
                AskingConfidence = true;
                if (presenter != null) presenter.ShowQuestion(Index, Questions.Count, ConfidenceAsk.Prompt, ConfidenceAsk.Labels);
                return true;
            }
            return Advance();
        }

        bool Advance()
        {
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