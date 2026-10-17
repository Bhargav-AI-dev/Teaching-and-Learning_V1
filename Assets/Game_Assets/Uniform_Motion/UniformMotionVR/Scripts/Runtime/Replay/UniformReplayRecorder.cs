using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Bounded, allocation-free recorder (pre-allocated ring of samples, sampled at a fixed logical rate).</summary>
    public sealed class UniformReplayRecorder : MonoBehaviour
    {
        [SerializeField, Min(64)] internal int capacity = 2048;
        [SerializeField, Min(10f)] internal float samplesPerSecond = 60f;

        UniformReplaySample[] samples;
        int count;
        float nextTime;

        public int Count => count;
        public float Duration => count > 0 ? samples[count - 1].Time : 0f;

        void Awake() { Ensure(); }

        void Ensure() { if (samples == null || samples.Length != capacity) samples = new UniformReplaySample[capacity]; }

        public void Begin()
        {
            Ensure();
            count = 0;
            nextTime = 0f;
        }

        public void Record(UniformReplaySample s)
        {
            Ensure();
            if (count >= samples.Length) return;
            if (count > 0 && s.Time < nextTime && s.TargetVisible == samples[count - 1].TargetVisible && s.BallVisible == samples[count - 1].BallVisible) return;
            samples[count++] = s;
            nextTime = s.Time + 1f / samplesPerSecond;
        }

        public UniformReplaySample Get(int index) { return samples[index]; }

        /// <summary>Linear interpolation between recorded samples at a logical time.</summary>
        public bool TrySample(float time, out UniformReplaySample sample)
        {
            sample = default;
            if (count == 0) return false;
            if (time <= samples[0].Time) { sample = samples[0]; return true; }
            for (int i = 1; i < count; i++)
            {
                if (samples[i].Time < time) continue;
                var a = samples[i - 1];
                var b = samples[i];
                float span = Mathf.Max(1e-5f, b.Time - a.Time);
                float f = Mathf.Clamp01((time - a.Time) / span);
                sample = new UniformReplaySample(time, Vector3.Lerp(a.Ball, b.Ball, f), a.BallVisible && b.BallVisible, Vector3.Lerp(a.Target, b.Target, f), a.TargetVisible && b.TargetVisible);
                return true;
            }
            sample = samples[count - 1];
            return true;
        }
    }
}