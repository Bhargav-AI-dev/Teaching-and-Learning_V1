using System;
using System.Collections.Generic;
using DistanceTimeGraph.Logic;
using TeachingAndLearning.StudentData;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DistanceTimeGraph
{
    /// FINAL CHECK · WHAT DID YOU DISCOVER? One to three questions on one panel (unused rows are hidden). SUBMIT
    /// ANSWERS is enabled only when every question has an answer, and nothing says right or wrong until submitted.
    public class AssessmentManager : MonoBehaviour
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI[] prompts = new TextMeshProUGUI[3];
        public Button[] options = new Button[9];   // question q, option o is options[q * 3 + o]
        public TextMeshProUGUI[] marks = new TextMeshProUGUI[3];
        public Button submit;
        public TextMeshProUGUI submitHint;
        public GameObject resultRoot;
        public TextMeshProUGUI resultTitle, resultMessage;
        public Button resultButton;

        static readonly Color Idle = new Color(0.1f, 0.24f, 0.5f);
        static readonly Color Chosen = new Color(0.16f, 0.5f, 0.95f);

        IList<AssessmentQuestion> questions;
        int[] answers;
        readonly int[] sure = new int[3];
        bool submitted, askingSure;
        Action<List<int>> onRoute;
        Action<IList<AssessmentQuestion>, int[], List<int>> onSubmitted;

        /// Every option the student picks (also a changed one), for the session log.
        public Action<AssessmentQuestion, int> AnswerChosen;
        /// study.json askConfidence: the first SUBMIT asks how sure the student is of each answer (level 1..3 goes
        /// here); the second submits.
        public bool askConfidence;
        public Action<AssessmentQuestion, int> ConfidenceChosen;

        int Count => questions.Count;

        /// Shows `shownQuestions` (1-3, already filled with the student's numbers). On submit, `submittedCallback`
        /// gets the answers and the levels to practise again; the result button passes those levels to `routeChosen`.
        public void Open(IList<AssessmentQuestion> shownQuestions, int[] answerSheet, Action<List<int>> routeChosen,
            Action<IList<AssessmentQuestion>, int[], List<int>> submittedCallback)
        {
            gameObject.SetActive(true);
            questions = shownQuestions;
            answers = answerSheet;
            for (int i = 0; i < answers.Length; i++) answers[i] = -1;
            for (int i = 0; i < sure.Length; i++) sure[i] = -1;
            submitted = false;
            askingSure = false;
            onRoute = routeChosen;
            onSubmitted = submittedCallback;
            title.text = Assessment.Title;
            for (int q = 0; q < 3; q++)
            {
                bool used = q < Count;
                prompts[q].gameObject.SetActive(used);
                marks[q].gameObject.SetActive(used);
                for (int o = 0; o < 3; o++) options[q * 3 + o].gameObject.SetActive(used);
                if (!used) continue;
                marks[q].text = "";
                for (int o = 0; o < 3; o++)
                {
                    int qq = q, oo = o;
                    UiKit.OnClick(options[q * 3 + o], () => Choose(qq, oo));
                    options[q * 3 + o].interactable = true;
                }
            }
            Label();
            UiKit.OnClick(submit, Submit);
            resultRoot.SetActive(false);
            Paint();
        }

        /// The questions and their options, or while asking how sure: the chosen answer and the confidence levels.
        void Label()
        {
            for (int q = 0; q < Count; q++)
            {
                prompts[q].text = askingSure
                    ? $"{q + 1}.  Your answer: {(char)('A' + answers[q])}.  {questions[q].options[answers[q]]}   {ConfidenceAsk.Prompt}"
                    : $"{q + 1}.  {questions[q].prompt}";
                for (int o = 0; o < 3; o++)
                    UiKit.SetLabel(options[q * 3 + o], askingSure ? ConfidenceAsk.Labels[o] : $"{(char)('A' + o)}.  {questions[q].options[o]}");
            }
        }

        public void Close() => gameObject.SetActive(false);

        public void Choose(int q, int o)
        {
            if (submitted || q >= Count) return;
            if (askingSure)
            {
                sure[q] = ConfidenceAsk.Level(o);
                ConfidenceChosen?.Invoke(questions[q], sure[q]);
                Paint();
                return;
            }
            answers[q] = o;
            AnswerChosen?.Invoke(questions[q], o);
            Paint();
        }

        void Paint()
        {
            bool all = Assessment.AllAnswered(askingSure ? sure : answers, Count);
            submit.interactable = all && !submitted;
            submit.gameObject.SetActive(!submitted);
            int left = 0;
            for (int q = 0; q < Count; q++) if ((askingSure ? sure[q] : answers[q]) < 0) left++;
            submitHint.text = submitted ? "" : askingSure ? (all ? "Submit when ready." : $"How sure are you of each answer? ({left} left)")
                : all ? "All answered. Submit when ready." : $"Answer every question ({left} left).";
            for (int q = 0; q < Count; q++)
                for (int o = 0; o < 3; o++)
                {
                    var img = options[q * 3 + o].GetComponent<Image>();
                    Color c = (askingSure ? sure[q] == ConfidenceAsk.Level(o) : answers[q] == o) ? Chosen : Idle;
                    if (submitted)
                    {
                        bool right = o == questions[q].correct;
                        c = right ? Palette.Green : answers[q] == o ? Palette.Red : Idle.WithAlpha(0.6f);
                    }
                    img.color = c;
                }
        }

        public void Submit()
        {
            if (submitted || !Assessment.AllAnswered(answers, Count)) return;
            if (askConfidence && !askingSure) { askingSure = true; Label(); Paint(); return; }
            if (askingSure && !Assessment.AllAnswered(sure, Count)) return;
            if (askingSure) { askingSure = false; Label(); }
            submitted = true;
            int score = Assessment.Score(questions, answers);
            var missed = Assessment.MissedLevels(questions, answers);
            for (int q = 0; q < Count; q++)
            {
                bool right = answers[q] == questions[q].correct;
                marks[q].text = right ? "CORRECT" : "NOT QUITE";
                marks[q].color = right ? Palette.Green : Palette.Orange;
                // The options stay interactable (so their colours are not greyed out), but Choose ignores them now.
            }
            Paint();
            resultRoot.SetActive(true);
            resultTitle.text = Assessment.ResultTitle(score, Count);
            resultTitle.color = missed.Count == 0 ? Palette.Green : score > 0 ? Palette.Yellow : Palette.Orange;
            resultMessage.text = Assessment.ResultMessage(missed);
            UiKit.SetLabel(resultButton, Assessment.ResultButton(missed));
            UiKit.OnClick(resultButton, () => onRoute?.Invoke(missed));
            onSubmitted?.Invoke(questions, answers, missed);
            Dtg.Log($"assessment submitted: answers {string.Join(",", answers)} score {score}/{Count}, {Assessment.RouteName(missed)}");
        }
    }
}
