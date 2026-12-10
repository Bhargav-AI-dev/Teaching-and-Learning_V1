namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>One recorded interval: start/end time and position, taken from the motion model at the checkpoint.</summary>
    public readonly struct SkyBridgeIntervalSample
    {
        public readonly int index;
        public readonly double tStart, tEnd, xStart, xEnd;

        public SkyBridgeIntervalSample(int index, double tStart, double tEnd, double xStart, double xEnd)
        {
            this.index = index;
            this.tStart = tStart;
            this.tEnd = tEnd;
            this.xStart = xStart;
            this.xEnd = xEnd;
        }

        public double Duration => tEnd - tStart;
        public double Distance => xEnd - xStart;
        public double AverageSpeed => SkyBridgeMath.AverageSpeed(Distance, Duration);

        /// <summary>"5 s • 3 m"</summary>
        public string Strip => SkyBridgeMath.Format(Duration) + " s • " + SkyBridgeMath.Format(Distance) + " m";
    }
}
