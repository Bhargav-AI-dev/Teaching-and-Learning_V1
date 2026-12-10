namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// One measured span of the bridge for the current attempt: constant speed inside the span, so its average speed
    /// equals that speed. index is 0-based; repairNumber is 1-based among the missing spans (0 for an existing span).
    /// </summary>
    public readonly struct SkyBridgeSegmentData
    {
        public readonly int index;
        public readonly double speed;
        public readonly double duration;
        public readonly double length;
        public readonly double xStart, xEnd;
        public readonly double tStart, tEnd;
        public readonly bool existing;
        public readonly int repairNumber;

        public SkyBridgeSegmentData(int index, double length, double duration, double xStart, double tStart, bool existing, int repairNumber)
        {
            this.index = index;
            this.length = length;
            this.duration = duration;
            speed = SkyBridgeMath.AverageSpeed(length, duration);
            this.xStart = xStart;
            xEnd = xStart + length;
            this.tStart = tStart;
            tEnd = tStart + duration;
            this.existing = existing;
            this.repairNumber = repairNumber;
        }

        public bool Missing => !existing;
    }
}
