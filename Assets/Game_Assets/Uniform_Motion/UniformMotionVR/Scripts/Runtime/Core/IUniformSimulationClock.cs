using System;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Authoritative logical clock for all assessed motion. It never touches Time.timeScale.</summary>
    public interface IUniformSimulationClock
    {
        /// <summary>Logical simulation time in seconds.</summary>
        float Time { get; }
        bool IsPaused { get; }
        void SetPaused(bool paused);
        /// <summary>Raised after the clock advanced from the first to the second logical time.</summary>
        event Action<float, float> Stepped;
    }
}