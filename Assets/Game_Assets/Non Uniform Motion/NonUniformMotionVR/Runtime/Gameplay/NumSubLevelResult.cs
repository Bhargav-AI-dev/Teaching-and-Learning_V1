using System;
using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>The learner's readings from one sub-level ride (kept for the results board and the final questions).</summary>
    [Serializable]
    public sealed class NumSubLevelResult
    {
        public int level;
        public NumMeasureMode mode;
        /// <summary>Gate spacing in metres (Distance mode) or marker interval in seconds (Time mode).</summary>
        public float spacing;
        public string variantId;
        public List<NumGapRow> rows = new List<NumGapRow>();
        public float duration;

        public int MinIndex(Func<NumGapRow, float> value)
        {
            int best = -1;
            for (int i = 0; i < rows.Count; i++) if (best < 0 || value(rows[i]) < value(rows[best])) best = i;
            return best;
        }

        public int MaxIndex(Func<NumGapRow, float> value)
        {
            int best = -1;
            for (int i = 0; i < rows.Count; i++) if (best < 0 || value(rows[i]) > value(rows[best])) best = i;
            return best;
        }
    }
}