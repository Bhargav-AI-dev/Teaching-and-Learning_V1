using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Stores the 10 Hz samples and checkpoint samples taken from the simulation clock. The dashboard, graph,
    /// checkpoint cards, questions and feedback all read from here.
    /// </summary>
    public sealed class NumMotionRecorder : MonoBehaviour
    {
        readonly List<NumMotionSample> samples = new List<NumMotionSample>();
        readonly List<NumCheckpointResult> checkpoints = new List<NumCheckpointResult>();

        public event Action<NumMotionSample> SampleRecorded;
        public event Action<NumCheckpointResult> CheckpointRecorded;
        public event Action Cleared;

        public IReadOnlyList<NumMotionSample> Samples => samples;
        public IReadOnlyList<NumCheckpointResult> Checkpoints => checkpoints;
        public List<NumMotionSample> SampleList => samples;
        public List<NumCheckpointResult> CheckpointList => checkpoints;
        public bool HasSamples => samples.Count > 0;
        public NumMotionSample Latest => samples.Count > 0 ? samples[samples.Count - 1] : default;
        /// <summary>The live state of the cart (updated every fixed step, not only at 10 Hz).</summary>
        public NumMotionSample Current { get; private set; }
        public string VariantId { get; private set; } = "";

        public void ResetRecording(string variantId)
        {
            samples.Clear();
            checkpoints.Clear();
            VariantId = variantId ?? "";
            Current = default;
            Cleared?.Invoke();
        }

        public void SetCurrent(NumMotionSample s) { Current = s; }

        public void Record(NumMotionSample s)
        {
            if (samples.Count > 0 && s.time <= samples[samples.Count - 1].time + 1e-5f) return;
            samples.Add(s);
            Current = s;
            SampleRecorded?.Invoke(s);
        }

        public void RecordCheckpoint(NumCheckpointResult c)
        {
            for (int i = 0; i < checkpoints.Count; i++) if (checkpoints[i].checkpointId == c.checkpointId) return;
            checkpoints.Add(c);
            CheckpointRecorded?.Invoke(c);
        }

        public NumCheckpointResult Checkpoint(string id)
        {
            foreach (var c in checkpoints) if (c.checkpointId == id) return c;
            return null;
        }

        public NumMotionSample SampleAtTime(float t)
        {
            NumMotionSample best = default;
            foreach (var s in samples) { if (s.time <= t + 1e-4f) best = s; else break; }
            return best;
        }

        public bool TryMinMax(out NumMotionSample min, out NumMotionSample max)
        {
            min = max = default;
            if (samples.Count == 0) return false;
            min = max = samples[0];
            foreach (var s in samples) { if (s.speed < min.speed) min = s; if (s.speed > max.speed) max = s; }
            return true;
        }
    }
}