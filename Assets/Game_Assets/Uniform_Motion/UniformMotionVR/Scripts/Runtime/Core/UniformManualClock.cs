using System;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Deterministic clock for tests: time only moves when Advance is called.</summary>
    public sealed class UniformManualClock : IUniformSimulationClock
    {
        double time;
        bool paused;

        public float Time => (float)time;
        public bool IsPaused => paused;
        public event Action<float, float> Stepped;

        public void SetPaused(bool value) { paused = value; }

        public void Advance(float seconds)
        {
            if (paused || seconds <= 0f) return;
            float previous = Time;
            time += seconds;
            Stepped?.Invoke(previous, Time);
        }
    }
}