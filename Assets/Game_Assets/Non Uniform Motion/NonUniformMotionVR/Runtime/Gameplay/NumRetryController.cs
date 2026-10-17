namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Counts failures per level and adds one scaffold per repeated failure, never lowering the objective:
    /// 1 highlight the two relevant checkpoints, 2 animate one-second spacing, 3 show the substitution, 4 fewer choices.</summary>
    public sealed class NumRetryController
    {
        public const int HighlightCheckpoints = 1;
        public const int AnimateSpacing = 2;
        public const int ShowSubstitution = 3;
        public const int FewerChoices = 4;

        readonly NumSessionProgress progress;

        public NumRetryController(NumSessionProgress progress) { this.progress = progress; }

        public int ScaffoldFor(int level) { return progress.Scaffold(level); }

        public int RegisterFailure(int level)
        {
            int s = System.Math.Min(FewerChoices, progress.Scaffold(level) + 1);
            progress.SetScaffold(level, s);
            return s;
        }

        public static string Describe(int scaffold)
        {
            switch (scaffold)
            {
                case HighlightCheckpoints: return "Hint added: the two checkpoints that matter now glow.";
                case AnimateSpacing: return "Hint added: the one-second markers now pulse, so you can compare their gaps.";
                case ShowSubstitution: return "Hint added: the formula and the numbers are shown with the question.";
                case FewerChoices: return "Hint added: fewer answer choices.";
                default: return "";
            }
        }
    }
}