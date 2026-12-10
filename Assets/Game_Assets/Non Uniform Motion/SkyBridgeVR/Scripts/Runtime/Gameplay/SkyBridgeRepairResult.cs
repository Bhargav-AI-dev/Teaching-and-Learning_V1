namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>The judged answer for one missing link. required is the authoritative span length (geometry always
    /// uses it, never the typed value).</summary>
    public sealed class SkyBridgeRepairResult
    {
        public readonly bool correct;
        public readonly double entered;
        public readonly double required;
        public readonly double speed;
        public readonly double duration;
        public readonly string variantId;
        public readonly int attemptId;
        public readonly int segmentIndex;
        public readonly int repairNumber;

        public SkyBridgeRepairResult(bool correct, double entered, SkyBridgeSegmentData segment, string variantId, int attemptId)
        {
            this.correct = correct;
            this.entered = entered;
            required = segment.length;
            speed = segment.speed;
            duration = segment.duration;
            this.variantId = variantId;
            this.attemptId = attemptId;
            segmentIndex = segment.index;
            repairNumber = segment.repairNumber;
        }

        public double Error => entered - required;

        /// <summary>"d = 0.6 × 5 = 3 m" — shown only after the answer was submitted.</summary>
        public string Substitution =>
            "d = " + SkyBridgeMath.Format(speed) + " × " + SkyBridgeMath.Format(duration) + " = " + SkyBridgeMath.Format(required) + " m";
    }
}
