using System;
using System.Collections.Generic;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>A simple three-option m/s question for the rescue countdown.</summary>
    public sealed class ArRescueQuestion
    {
        public string Prompt;
        public string[] Options;
        public int CorrectIndex;
        public string Explanation;
        /// <summary>0 speed = distance / time, 1 average speed of a steady speed-up, 2 distance = speed x time.</summary>
        public int Kind;

        public string CorrectText { get { return Options[CorrectIndex]; } }
    }

    /// <summary>
    /// Generates rescue questions from distance, time and speed (m/s). Answers are whole numbers, the three options are always
    /// distinct, and the correct option moves between positions. Deterministic for a given seed.
    /// </summary>
    public static class ArRescueQuestionBank
    {
        struct Case { public int Distance, Time; public Case(int d, int t) { Distance = d; Time = t; } }

        static readonly Case[] Cases =
        {
            new Case(200, 10), new Case(300, 6), new Case(450, 9), new Case(120, 4), new Case(600, 10), new Case(240, 8),
            new Case(350, 7), new Case(180, 6), new Case(500, 5), new Case(90, 3)
        };

        public const int KindCount = 3;

        public static int CaseCount { get { return Cases.Length; } }

        static string Unit(int v) { return v + " m/s"; }

        public static ArRescueQuestion Create(int seed)
        {
            var rng = new Random(seed);
            var c = Cases[rng.Next(Cases.Length)];
            int kind = rng.Next(KindCount);
            return Build(c.Distance, c.Time, kind, rng);
        }

        /// <summary>A question of one kind (a student's plan orders the kinds); the numbers still come from the seed.</summary>
        public static ArRescueQuestion Create(int seed, int kind)
        {
            var rng = new Random(seed);
            var c = Cases[rng.Next(Cases.Length)];
            rng.Next(KindCount);   // the same number sequence as Create(seed)
            return Build(c.Distance, c.Time, ((kind % KindCount) + KindCount) % KindCount, rng);
        }

        /// <summary>Builds a specific question (also used by the tests).</summary>
        public static ArRescueQuestion Build(int distance, int time, int kind, Random rng)
        {
            int speed = distance / time;
            string prompt, expl;
            int correct;
            List<int> wrong;
            switch (kind)
            {
                case 1:
                    // average speed of a steady speed-up from rest
                    int top = speed * 2;
                    prompt = "The rocket speeds up steadily from rest to " + top + " m/s. What is its average speed?";
                    correct = speed;
                    wrong = new List<int> { top, top * 2, speed + 10, Math.Max(1, speed - 10) };
                    expl = "Average speed = (0 + " + top + ") \u00F7 2 = " + speed + " m/s.";
                    break;
                case 2:
                    prompt = "The rocket flies at " + speed + " m/s for " + time + " s. How far does it go?";
                    correct = distance;
                    wrong = new List<int> { speed + time, distance + 100, Math.Max(1, distance - 100), speed * 10 };
                    expl = "Distance = speed \u00D7 time = " + speed + " \u00D7 " + time + " = " + distance + " m.";
                    break;
                default:
                    prompt = "The rocket covered " + distance + " m in " + time + " s. What speed is needed (m/s)?";
                    correct = speed;
                    wrong = new List<int> { distance - time, distance + time, distance * time / 10, speed * 2, speed + 10 };
                    expl = "Speed = distance \u00F7 time = " + distance + " \u00F7 " + time + " = " + speed + " m/s.";
                    break;
            }
            var opts = new List<int> { correct };
            foreach (int w in wrong)
            {
                if (w > 0 && !opts.Contains(w)) opts.Add(w);
                if (opts.Count == 3) break;
            }
            int pad = 1;
            while (opts.Count < 3) { int cand = correct + 10 * pad++; if (!opts.Contains(cand)) opts.Add(cand); }
            // shuffle (Fisher-Yates), then locate the correct option
            for (int i = opts.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); int tmp = opts[i]; opts[i] = opts[j]; opts[j] = tmp; }
            string unit = kind == 2 ? " m" : " m/s";
            var texts = new string[3];
            for (int i = 0; i < 3; i++) texts[i] = opts[i] + unit;
            return new ArRescueQuestion { Prompt = prompt, Options = texts, CorrectIndex = opts.IndexOf(correct), Explanation = expl, Kind = kind == 1 || kind == 2 ? kind : 0 };
        }
    }
}