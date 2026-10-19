namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Result of validating a row: verdict, a conceptual hint (never the answer placement) and whether the order is canonical.</summary>
    public sealed class EomRowCheck
    {
        public EomRowVerdict Verdict;
        public string Message = string.Empty;
        public bool Canonical;
        public int TermIndex = -1;
        public bool Correct { get { return Verdict == EomRowVerdict.Correct; } }
    }
}