// LevelRules: per-level speed buttons (L1 multiples of 4: 4-20, L2 of 3: 3-15, L3 of 2: 2-10; belt speed = number / 10 m/s), box goals
// (5 / 8 / 12) and 5 lives (a box that runs off the belt end or is dropped on the floor costs a life).
using System;

namespace SpeedParcelSort
{
    public enum RoundOutcome { Running, OrderComplete, OutOfLives }

    public sealed class LevelSpec
    {
        public int level;
        public int goal;
        public int lives;
        public LevelSpec(int level, int goal, int lives) { this.level = level; this.goal = goal; this.lives = lives; }
    }

    public static class LevelRules
    {
        public const int Lives = 5;
        public const double NumberToMps = 0.1;
        static readonly int[][] Labels = { new[] { 4, 8, 12, 16, 20 }, new[] { 3, 6, 9, 12, 15 }, new[] { 2, 4, 6, 8, 10 } };
        static readonly int[] Goals = { 5, 8, 12 };

        public static LevelSpec Spec(int level) { return new LevelSpec(level, Goals[Clamp(level) - 1], Lives); }
        public static int[] SpeedLabels(int level) { return (int[])Labels[Clamp(level) - 1].Clone(); }

        public static double[] SpeedsMps(int level)
        {
            var l = Labels[Clamp(level) - 1];
            var s = new double[l.Length];
            for (int i = 0; i < l.Length; i++) s[i] = l[i] * NumberToMps;
            return s;
        }

        static int Clamp(int level) { return Math.Max(1, Math.Min(3, level)); }

        public static int LivesLeft(LevelSpec spec, ScoreLedger l) { return Math.Max(0, spec.lives - l.Missed); }

        public static RoundOutcome Evaluate(LevelSpec spec, ScoreLedger l)
        {
            if (l.Missed >= spec.lives) return RoundOutcome.OutOfLives;
            if (l.Correct >= spec.goal) return RoundOutcome.OrderComplete;
            return RoundOutcome.Running;
        }

        public static bool Passed(LevelSpec spec, ScoreLedger l) { return l.Correct >= spec.goal && l.Missed < spec.lives; }
    }
}