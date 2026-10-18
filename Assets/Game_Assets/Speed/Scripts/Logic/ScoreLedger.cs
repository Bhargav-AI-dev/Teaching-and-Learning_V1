// ScoreLedger: running score, streak and counters for one level attempt. Score never drops below 0.
using System;

namespace SpeedParcelSort
{
    public struct SortAward
    {
        public int basePoints, speedBonus, combo, applied;
        public int Total { get { return basePoints + speedBonus + combo; } }
    }

    public sealed class ScoreLedger
    {
        public int Score { get; private set; }
        public int Streak { get; private set; }
        public int BestStreak { get; private set; }
        public int Correct { get; private set; }
        public int Wrong { get; private set; }
        public int Missed { get; private set; }
        public int TimeBonus { get; private set; }
        public int QuizCorrect { get; private set; }
        public int QuizAnswered { get; private set; }
        readonly int[] correctPerBelt = new int[2];

        public int CorrectOnBelt(int belt) { return belt >= 0 && belt < 2 ? correctPerBelt[belt] : 0; }

        public void Reset()
        {
            Score = Streak = BestStreak = Correct = Wrong = Missed = TimeBonus = QuizCorrect = QuizAnswered = 0;
            correctPerBelt[0] = correctPerBelt[1] = 0;
        }

        int Apply(int delta)
        {
            int before = Score;
            Score = Math.Max(0, Score + delta);
            return Score - before;
        }

        public SortAward RegisterCorrect(double beltSpeed, int belt)
        {
            Correct++;
            if (belt >= 0 && belt < 2) correctPerBelt[belt]++;
            Streak++;
            if (Streak > BestStreak) BestStreak = Streak;
            var a = new SortAward
            {
                basePoints = ScoreRules.Correct,
                speedBonus = ScoreRules.HasSpeedBonus(beltSpeed) ? ScoreRules.SpeedBonus : 0,
                combo = ScoreRules.IsComboStep(Streak) ? ScoreRules.Combo : 0
            };
            a.applied = Apply(a.Total);
            return a;
        }

        public int RegisterWrong() { Wrong++; Streak = 0; return Apply(ScoreRules.Wrong); }
        public int RegisterMissed() { Missed++; Streak = 0; return Apply(ScoreRules.Missed); }

        public int RegisterQuiz(bool correct)
        {
            QuizAnswered++;
            if (!correct) return 0;
            QuizCorrect++;
            return Apply(ScoreRules.QuizCorrect);
        }

        public int RegisterTimeBonus(double secondsLeft)
        {
            int b = Math.Max(0, (int)Math.Floor(secondsLeft + 1e-9)) * ScoreRules.TimeBonusPerSecond;
            TimeBonus = b;
            return Apply(b);
        }

        /// <summary>accuracy = correct / (correct + wrong + missed).</summary>
        public double Accuracy
        {
            get
            {
                int n = Correct + Wrong + Missed;
                return n == 0 ? 0 : (double)Correct / n;
            }
        }
    }
}