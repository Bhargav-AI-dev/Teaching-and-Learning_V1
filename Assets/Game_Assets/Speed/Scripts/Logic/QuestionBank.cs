// QuestionBank: seeded Level 1 challenge (Q1/Q3/Q5 observation with distinct hidden speeds, Q2/Q4 word problems).
using System;
using System.Collections.Generic;

namespace SpeedParcelSort
{
    public static class QuestionBank
    {
        public struct Word { public string text; public double d, t; public Word(string text, double d, double t) { this.text = text; this.d = d; this.t = t; } }

        public static readonly Word[] Words =
        {
            new Word("A box takes 5 seconds to move 2 m. What is its speed?", 2, 5),
            new Word("A box moves 4 m in 4 seconds. What is its speed?", 4, 4),
            new Word("A box moves 3 m in 5 seconds. What is its speed?", 3, 5),
            new Word("A box moves 1.6 m in 2 seconds. What is its speed?", 1.6, 2),
            new Word("A box moves 2 m in 10 seconds. What is its speed?", 2, 10),
            new Word("A box moves 1.2 m in 3 seconds. What is its speed?", 1.2, 3),
            new Word("Which speed covers 2 m in 2.5 seconds?", 2, 2.5),
        };

        public static void Shuffle<T>(IList<T> list, Random rnd)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                T tmp = list[i]; list[i] = list[j]; list[j] = tmp;
            }
        }

        public static List<Question> BuildAttempt(int seed)
        {
            var rnd = new Random(seed);
            var speeds = new List<double>(SpeedMath.Speeds);
            Shuffle(speeds, rnd);
            var idx = new List<int>();
            for (int i = 0; i < Words.Length; i++) idx.Add(i);
            Shuffle(idx, rnd);

            var q = new List<Question>(5);
            for (int n = 0; n < 5; n++)
            {
                if (n % 2 == 0)
                {
                    double v = speeds[n / 2];
                    q.Add(new Question
                    {
                        kind = QuestionKind.Observation,
                        text = "Watch the glowing box go from A to B (2 m). What is the belt speed?",
                        distance = SpeedMath.MarkerDistance,
                        time = SpeedMath.MarkerDistance / v,
                        answer = v
                    });
                }
                else
                {
                    Word w = Words[idx[n / 2]];
                    q.Add(new Question
                    {
                        kind = QuestionKind.WordProblem,
                        text = w.text,
                        distance = w.d,
                        time = w.t,
                        answer = SpeedMath.Speeds[SpeedMath.SpeedIndex(w.d / w.t)]
                    });
                }
            }
            return q;
        }

        public static bool IsCorrect(Question q, double chosen) { return Math.Abs(q.answer - chosen) < 1e-6; }
    }
}