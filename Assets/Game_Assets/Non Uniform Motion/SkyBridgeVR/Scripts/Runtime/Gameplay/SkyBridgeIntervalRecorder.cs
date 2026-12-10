using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Records each completed interval at its checkpoint from the analytical model and the motion clock (never from
    /// the headset). A sample is only accepted for the next interval in order and when the clock sits on its end.
    /// </summary>
    public sealed class SkyBridgeIntervalRecorder
    {
        readonly List<SkyBridgeIntervalSample> samples = new List<SkyBridgeIntervalSample>(6);

        public IReadOnlyList<SkyBridgeIntervalSample> Samples => samples;
        public int Count => samples.Count;

        public void Clear() => samples.Clear();

        public bool Record(SkyBridgeMotionModel model, int segmentIndex, ISkyBridgeClock clock)
        {
            if (model == null || segmentIndex != samples.Count || segmentIndex >= model.Count) return false;
            var s = model[segmentIndex];
            if (!SkyBridgeMath.NearlyEqual(clock.Time, s.tEnd)) return false;
            double xStart = model.PositionAt(s.tStart);
            double xEnd = model.PositionAt(clock.Time);
            samples.Add(new SkyBridgeIntervalSample(segmentIndex, s.tStart, clock.Time, xStart, xEnd));
            return true;
        }

        public double TotalDistance
        {
            get { double d = 0; foreach (var s in samples) d += s.Distance; return d; }
        }

        public double TotalTime
        {
            get { double t = 0; foreach (var s in samples) t += s.Duration; return t; }
        }
    }
}
