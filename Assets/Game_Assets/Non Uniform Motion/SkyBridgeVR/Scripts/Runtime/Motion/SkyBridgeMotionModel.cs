using System;
using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Analytical piecewise-linear motion along the lane (+Z): constant speed inside each span, x = xStart +
    /// speed × (t − tStart). Positions are computed from the clock time, never by summing frame steps, and the span
    /// boundaries are returned exactly.
    /// </summary>
    public sealed class SkyBridgeMotionModel
    {
        readonly SkyBridgeSegmentData[] segments;

        public SkyBridgeMotionModel(IList<SkyBridgeSegmentData> segments)
        {
            if (segments == null || segments.Count == 0) throw new ArgumentException("The motion model needs segments.");
            this.segments = new SkyBridgeSegmentData[segments.Count];
            segments.CopyTo(this.segments, 0);
        }

        public int Count => segments.Length;
        public SkyBridgeSegmentData this[int i] => segments[i];
        public double TotalDistance => segments[segments.Length - 1].xEnd;
        public double TotalTime => segments[segments.Length - 1].tEnd;

        public int SegmentIndexAt(double t)
        {
            if (t <= 0) return 0;
            for (int i = 0; i < segments.Length; i++) if (t < segments[i].tEnd) return i;
            return segments.Length - 1;
        }

        public double PositionAt(double t)
        {
            if (t <= 0) return 0;
            if (t >= TotalTime) return TotalDistance;
            var s = segments[SegmentIndexAt(t)];
            if (t >= s.tEnd) return s.xEnd;
            return s.xStart + s.speed * (t - s.tStart);
        }

        public double SpeedAt(double t) => segments[SegmentIndexAt(t)].speed;

        /// <summary>Positions at every equal-time boundary (t = 0, dt, 2dt … T): the evidence ticks.</summary>
        public double[] BoundaryPositions()
        {
            var x = new double[segments.Length + 1];
            for (int i = 0; i < segments.Length; i++) x[i + 1] = segments[i].xEnd;
            return x;
        }
    }
}
