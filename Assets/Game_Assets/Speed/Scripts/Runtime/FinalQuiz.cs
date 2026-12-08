// FinalQuiz: after Level 3, three speed questions (speed = distance / time, answers 0.2 - 1.0 m/s, drawn from the
// question bank, or the 3 the student's plan names). Correct = green flash, wrong = orange flash with the worked answer;
// the final results show the score. The answers are logged for the personalisation agent.
using System.Collections.Generic;
using UnityEngine;
using TeachingAndLearning.StudentData;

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
        readonly List<int> words = new List<int>();
        readonly List<int> answers = new List<int>();
        int index;
        float nextTimer;
        bool waiting;
        bool askSure;               // study.json askConfidence: "how sure are you?" before the feedback
        float pending = -1f;        // the answer waiting for its confidence

        public void Begin()
        {
            qs = new List<Question>();
            words.Clear();
            answers.Clear();
            var idx = new List<int>();
            if (gm.Plan != null && gm.Plan.questions.Count == Count) idx.AddRange(gm.Plan.questions);
            else
            {
                var rnd = new System.Random((int)(System.DateTime.Now.Ticks % 100000));
                for (int i = 0; i < QuestionBank.Words.Length; i++) idx.Add(i);
                QuestionBank.Shuffle(idx, rnd);
            }
            for (int i = 0; i < Count; i++)
            {
                words.Add(idx[i]);
                var w = QuestionBank.Words[idx[i]];
                qs.Add(new Question { text = w.text, distance = w.d, time = w.t, answer = SpeedMath.Speeds[SpeedMath.SpeedIndex(w.d / w.t)] });
            }
            index = -1;
            Correct = 0;
            Active = true;
            askSure = ConfidenceAsk.Enabled(gm.Logger);
            pending = -1f;
            Next();
        }

        void Next()
        {
            index++;
            waiting = false;
            if (index >= qs.Count) { Active = false; AnswersOpen = false; Log(); gm.Flow.Fire(FlowEvent.QuizDone); return; }
            gm.questions.ShowQuestion(index + 1, qs.Count, "Final Questions", qs[index].text);
            gm.questions.SetWatchAgain(false, 0);
            gm.questions.SetAnswersEnabled(true);
            if (gm.Logger != null) gm.Logger.QuestionShown(SpeedPlanLoader.QuestionId(words[index]));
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
            string id = SpeedPlanLoader.QuestionId(words[index]);
            if (pending >= 0f)
            {
                int level = ConfidenceAsk.Level(SpeedMath.SpeedIndex(v));
                if (level < 0) return;
                gm.Logger.Confidence(id, level);
                gm.questions.EndConfidence();
                v = pending;
                pending = -1f;
                Judge(v);
                return;
            }
            if (gm.Logger != null)
            {
                gm.Logger.AnswerPicked(id, SpeedMath.SpeedIndex(v));
                gm.Logger.QuestionHidden();
            }
            if (askSure) { pending = v; gm.questions.AskConfidence(); return; }
            Judge(v);
        }

        void Judge(float v)
        {
            var q = Current;
            bool ok = QuestionBank.IsCorrect(q, v);
            if (ok) Correct++;
            answers.Add(SpeedMath.SpeedIndex(v));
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

        public void End()
        {
            Active = false; waiting = false; AnswersOpen = false;
            if (pending >= 0f) { pending = -1f; gm.questions.EndConfidence(); }
        }

        /// <summary>The word problems (w1-w7), their concepts and the answers as option indices (0.2 .. 1.0 m/s).</summary>
        void Log()
        {
            if (gm.Logger == null) return;
            var ids = new List<string>(); var concepts = new List<string>(); var prompts = new List<string>(); var right = new List<int>();
            for (int i = 0; i < qs.Count; i++)
            {
                ids.Add(SpeedPlanLoader.QuestionId(words[i]));
                concepts.Add(SpeedPlanLoader.Concept(words[i]));
                prompts.Add(qs[i].text);
                right.Add(SpeedMath.SpeedIndex(qs[i].answer));
            }
            gm.Logger.Quiz(ids, concepts, prompts, answers, right, "final");
        }
    }
}