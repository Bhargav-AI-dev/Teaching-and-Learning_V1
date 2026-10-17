using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Bounded fixed-interval recorder. The buffer is allocated once; recording allocates nothing.</summary>
    public sealed class VelocityReplayRecorder : MonoBehaviour
    {
        [SerializeField] VelocityTuningProfile tuning;

        VelocityReplaySample[] samples;
        int count;
        float lastSampleTime;
        float interval = 0.1f;
        bool recording;
        VelocityReplayFlags pending;

        public int Count => count;
        public int Capacity => samples != null ? samples.Length : 0;
        public bool Recording => recording;
        public float Duration => count > 0 ? samples[count - 1].time : 0f;
        public float CausalTime { get; private set; }

        void Awake() { Allocate(); }

        public void Configure(VelocityTuningProfile profile) { tuning = profile; samples = null; Allocate(); }

        void Allocate()
        {
            interval = tuning != null ? tuning.replaySampleInterval : 0.1f;
            float maxSeconds = tuning != null ? tuning.replayMaxSeconds : 300f;
            int capacity = Mathf.CeilToInt(maxSeconds / Mathf.Max(0.01f, interval)) + 2;
            if (samples == null || samples.Length != capacity) samples = new VelocityReplaySample[capacity];
        }

        public void Begin()
        {
            if (samples == null) Allocate();
            count = 0;
            lastSampleTime = float.NegativeInfinity;
            recording = true;
            pending = VelocityReplayFlags.Start;
            CausalTime = 0f;
        }

        public void Mark(VelocityReplayFlags flag) { pending |= flag; }

        public void Sample(float time, VelocityTrainController a, VelocityTrainController b)
        {
            if (!recording || a == null || b == null) return;
            if (pending == VelocityReplayFlags.None && time - lastSampleTime < interval - 1e-4f) return;
            if (count >= samples.Length) { recording = false; return; }
            samples[count++] = new VelocityReplaySample
            {
                time = time,
                distanceA = a.RailDistance,
                distanceB = b.RailDistance,
                speedA = a.CurrentSpeed,
                speedB = b.CurrentSpeed,
                targetA = a.TargetSpeed,
                targetB = b.TargetSpeed,
                directionA = (sbyte)a.DirectionSign,
                directionB = (sbyte)b.DirectionSign,
                railA = (byte)Mathf.Clamp(a.RailIndex, 0, 255),
                railB = (byte)Mathf.Clamp(b.RailIndex, 0, 255),
                flags = pending
            };
            lastSampleTime = time;
            pending = VelocityReplayFlags.None;
        }

        public void End(float causalTime)
        {
            CausalTime = causalTime;
            recording = false;
        }

        public VelocityReplaySample Get(int index) { return samples[Mathf.Clamp(index, 0, Mathf.Max(0, count - 1))]; }
    }
}