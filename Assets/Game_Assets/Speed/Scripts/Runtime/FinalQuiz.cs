// FinalQuiz: after Level 3, three speed questions (speed = distance / time, answers 0.2 - 1.0 m/s, drawn from the
// question bank). Correct = green flash, wrong = orange flash with the worked answer; the final results show the score.
using System.Collections.Generic;
using UnityEngine;

namespace SpeedParcelSort
{
    public class FinalQuiz : MonoBehaviour
    {
        public GameManager gm;
        public const int Count = 3;

        public Question Current { get { return qs != null && index >= 0 && index < qs.Count ? qs[index] : null; } }
        public bool AnswersOpen { get; private set; }
        public int Correct { get; private set; }
        public bool Active { get; private set; }

        List<Question> qs;
        int index;
        float nextTimer;
        bool waiting;

        public void Begin()
        {
            qs = new List<Question>();
            var rnd = new System.Random((int)(System.DateTime.Now.Ticks % 100000));
            var idx = new List<int>();
            for (int i = 0; i < QuestionBank.Words.Length; i++) idx.Add(i);
            QuestionBank.Shuffle(idx, rnd);
            for (int i = 0; i < Count; i++)
            {
                var w = QuestionBank.Words[idx[i]];
                qs.Add(new Question { kind = QuestionKind.WordProblem, text = w.text, distance = w.d, time = w.t, answer = SpeedMath.Speeds[SpeedMath.SpeedIndex(w.d / w.t)] });
            }
            index = -1;
            Correct = 0;
            Active = true;
            Next();
        }

        void Next()
        {
            index++;
            waiting = false;
            if (index >= qs.Count) { Active = false; AnswersOpen = false; gm.Flow.Fire(FlowEvent.QuizDone); return; }
            gm.questions.ShowQuestion(index + 1, qs.Count, "Final Questions", qs[index].text);
            gm.questions.SetWatchAgain(false, 0);
            gm.questions.SetAnswersEnabled(true);
            Score();
            gm.guide.Say("Speed = distance \u00F7 time");
            AnswersOpen = true;
        }

        void Score()
        {
            gm.score.ShowText("QUIZ", "<color=#7EE39C>CORRECT " + Correct + " / " + qs.Count + "</color>\nQUESTION " + Mathf.Min(index + 1, qs.Count) + " / " + qs.Count);
        }

        public void OnAnswer(float v)
        {
            if (!Active || !AnswersOpen) return;
            var q = Current;
            bool ok = QuestionBank.IsCorrect(q, v);
            if (ok) Correct++;
            AnswersOpen = false;
            gm.questions.Feedback((ok ? "Correct! " : "Not quite: ") + q.Explain(), ok, v);
            Score();
            if (AudioService.Instance) AudioService.UI(ok ? AudioService.Instance.chime : AudioService.Instance.buzz);
            waiting = true;
            nextTimer = 2.5f;
        }

        void Update()
        {
            if (!waiting) return;
            nextTimer -= Time.deltaTime;
            if (nextTimer <= 0f) Next();
        }

        public void End() { Active = false; waiting = false; AnswersOpen = false; }
    }
}