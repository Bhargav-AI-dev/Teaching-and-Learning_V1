using System;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>
    /// Feature-owned pausable clock. Rendered frame time is converted into whole fixed logical steps, so motion
    /// evaluated from this clock is identical for any frame rate. Long frames are clamped (no catch-up spiral).
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class UniformSimulationClock : MonoBehaviour, IUniformSimulationClock
    {
        [SerializeField, Min(0.001f)] internal float stepSeconds = 1f / 120f;
        [SerializeField, Min(0.01f)] internal float maxFrameSeconds = 0.1f;

        long steps;
        float accumulator;
        bool paused;

        public float Time => (float)(steps * (double)stepSeconds);
        public bool IsPaused => paused;
        public float StepSeconds => stepSeconds;
        public event Action<float, float> Stepped;

        public void Configure(float step, float maxFrame) { stepSeconds = Mathf.Max(0.001f, step); maxFrameSeconds = Mathf.Max(0.01f, maxFrame); }

        public void SetPaused(bool value) { paused = value; }

        void Update()
        {
            if (paused) return;
            Advance(UnityEngine.Time.deltaTime);
        }

        /// <summary>Adds real frame time and raises one Stepped event covering all whole steps that elapsed.</summary>
        public void Advance(float frameSeconds)
        {
            if (paused || frameSeconds <= 0f) return;
            accumulator += Mathf.Min(frameSeconds, maxFrameSeconds);
            long n = (long)(accumulator / stepSeconds);
            if (n <= 0) return;
            accumulator -= n * stepSeconds;
            float previous = Time;
            steps += n;
            Stepped?.Invoke(previous, Time);
        }
    }
}