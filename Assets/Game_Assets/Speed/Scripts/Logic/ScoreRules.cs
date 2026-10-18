// ScoreRules: the exact point values of section 13 (correct, speed bonus, combo, wrong, missed, time bonus).
namespace SpeedParcelSort
{
    public static class ScoreRules
    {
        public const int Correct = 10;
        public const int SpeedBonus = 5;
        public const double SpeedBonusMinSpeed = 0.8;
        public const int Combo = 10;
        public const int ComboEvery = 3;
        public const int Wrong = -5;
        public const int Missed = -3;
        public const int QuizCorrect = 10;
        public const int TimeBonusPerSecond = 2;

        public static bool HasSpeedBonus(double beltSpeed) { return beltSpeed >= SpeedBonusMinSpeed - 1e-6; }
        public static bool IsComboStep(int streak) { return streak > 0 && streak % ComboEvery == 0; }
    }
}