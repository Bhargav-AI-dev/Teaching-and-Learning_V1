using System;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>The instantaneous sample captured when the cart crossed a checkpoint.</summary>
    [Serializable]
    public sealed class NumCheckpointResult
    {
        public string checkpointId;
        public string title;
        public NumMotionSample sample;
        public bool captured;

        public float Speed => sample.speed;
        public float Time => sample.time;
    }
}