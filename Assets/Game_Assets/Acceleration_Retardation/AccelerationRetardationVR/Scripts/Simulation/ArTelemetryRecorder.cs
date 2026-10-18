using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Bounded 10 Hz telemetry buffer. Samples are copied from the authoritative solver state; the graph reads them
    /// back unchanged. Recording stops when the buffer is full (the bound protects memory), never overwrites.
    /// </summary>
    public sealed class ArTelemetryRecorder : MonoBehaviour
    {
        public const double SampleInterval = 0.1;
        public const int DefaultCapacity = 2048;

        ArTelemetrySample[] buffer = new ArTelemetrySample[DefaultCapacity];
        int count;
        int stepsPerSample = 5;

        public int Count { get { return count; } }
        public int Capacity { get { return buffer.Length; } }
        public int StepsPerSample { get { return stepsPerSample; } }
        /// <summary>Incremented whenever the buffer changes, so views redraw only when needed.</summary>
        public int Version { get; private set; }

        public ArTelemetrySample this[int index]
        {
            get
            {
                if (index < 0 || index >= count) throw new System.IndexOutOfRangeException();
                return buffer[index];
            }
        }

        public bool TryGetLatest(out ArTelemetrySample sample)
        {
            if (count == 0) { sample = default(ArTelemetrySample); return false; }
            sample = buffer[count - 1];
            return true;
        }

        public void Configure(double fixedStep, int capacity)
        {
            stepsPerSample = Mathf.Max(1, Mathf.RoundToInt((float)(SampleInterval / fixedStep)));
            if (capacity > 0 && capacity != buffer.Length) buffer = new ArTelemetrySample[capacity];
            Clear();
        }

        public void Clear()
        {
            count = 0;
            Version++;
        }

        /// <summary>Records the sample when its step index is on the 10 Hz grid. Returns true when stored.</summary>
        public bool RecordIfDue(long stepIndex, in ArTelemetrySample sample)
        {
            if (stepIndex % stepsPerSample != 0) return false;
            return Record(sample);
        }

        /// <summary>Records unconditionally (used for the final evaluation sample).</summary>
        public bool Record(in ArTelemetrySample sample)
        {
            if (count >= buffer.Length) return false;
            if (count > 0 && buffer[count - 1].MissionTime >= sample.MissionTime - 1e-9) return false;
            buffer[count++] = sample;
            Version++;
            return true;
        }
    }
}
