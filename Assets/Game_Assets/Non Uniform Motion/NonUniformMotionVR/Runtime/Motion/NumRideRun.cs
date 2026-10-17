using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Result of a headless ride simulation.</summary>
    public sealed class NumRideRun
    {
        public readonly List<NumMotionSample> samples = new List<NumMotionSample>();
        public readonly List<NumCheckpointResult> checkpoints = new List<NumCheckpointResult>();
        public NumMotionSample finalSample;
        public NumMotionSample pauseSample;
        public bool finished;
        public bool stalled;
        public int safetyMinimumSteps;
        public float maxAcceleration;

        public NumCheckpointResult Checkpoint(string id)
        {
            foreach (var c in checkpoints) if (c.checkpointId == id) return c;
            return null;
        }

        /// <summary>Sample whose distance first reaches the given distance (linear search).</summary>
        public NumMotionSample SampleAtDistance(float d)
        {
            for (int i = 0; i < samples.Count; i++) if (samples[i].distance >= d) return samples[i];
            return samples.Count > 0 ? samples[samples.Count - 1] : default;
        }
    }
}