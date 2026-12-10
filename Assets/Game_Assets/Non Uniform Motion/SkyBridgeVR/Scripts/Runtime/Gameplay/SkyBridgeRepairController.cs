namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// The current repair request and its one-shot evaluation. Blank or malformed entries are not submissions (no
    /// life lost); the first well-formed submission for the request is judged and every later one is ignored, as is
    /// any submission carrying a stale attempt id.
    /// </summary>
    public sealed class SkyBridgeRepairController
    {
        SkyBridgeSegmentData segment;
        string variantId;
        int attemptId = -1;

        public bool Active { get; private set; }
        public bool Judged { get; private set; }
        public double Tolerance { get; set; } = SkyBridgeMath.DefaultTolerance;
        public int MaxChars { get; set; } = SkyBridgeMath.DefaultMaxEntryChars;
        public SkyBridgeSegmentData Segment => segment;

        public void Begin(SkyBridgeSegmentData missingSegment, string variant, int attempt)
        {
            segment = missingSegment;
            variantId = variant;
            attemptId = attempt;
            Active = true;
            Judged = false;
        }

        public void Cancel() { Active = false; }

        public bool CanSubmit(string text) => Active && !Judged && SkyBridgeMath.TryParseDistance(text, out _, MaxChars);

        /// <summary>The judged result, or null when the text is not a valid number or the request is not open.</summary>
        public SkyBridgeRepairResult Submit(string text, int attempt)
        {
            if (!SkyBridgeMath.TryParseDistance(text, out double value, MaxChars)) return null;
            return SubmitValue(value, attempt);
        }

        /// <summary>Judges a chosen length (from the three choices). Null when the request is not open or stale.</summary>
        public SkyBridgeRepairResult SubmitValue(double value, int attempt)
        {
            if (!Active || Judged || attempt != attemptId) return null;
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0) return null;
            Judged = true;
            Active = false;
            return new SkyBridgeRepairResult(SkyBridgeMath.Matches(value, segment.length, Tolerance), value, segment, variantId, attemptId);
        }
    }
}
