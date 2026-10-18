using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Converts variable render-frame time into whole fixed simulation steps. While paused it produces no steps, so no
    /// educational time elapses and no telemetry is recorded.
    /// </summary>
    public sealed class ArSimulationClock : MonoBehaviour
    {
        const double Epsilon = 1e-9;

        [Min(0.001f)] public double fixedStep = ArRocketKinematicsSolver.DefaultStep;
        [Min(1)] public int maxStepsPerFrame = 25;
        public bool paused;

        double accumulator;
        long totalSteps;

        public long TotalSteps { get { return totalSteps; } }

        /// <summary>Fraction of the next step already elapsed, for visual interpolation (0..1).</summary>
        public float Alpha { get { return fixedStep > 0.0 ? Mathf.Clamp01((float)(accumulator / fixedStep)) : 0f; } }

        public void ResetClock()
        {
            accumulator = 0.0;
            totalSteps = 0;
        }

        /// <summary>Adds frame time and returns how many fixed steps to simulate now. Excess backlog is dropped.</summary>
        public int Advance(double frameDelta)
        {
            if (paused || frameDelta <= 0.0 || fixedStep <= 0.0) return 0;
            accumulator += frameDelta;
            int steps = (int)System.Math.Floor(accumulator / fixedStep + Epsilon);
            if (steps <= 0) return 0;
            accumulator -= steps * fixedStep;
            if (accumulator < 0.0) accumulator = 0.0;
            if (steps > maxStepsPerFrame) steps = maxStepsPerFrame;
            totalSteps += steps;
            return steps;
        }
    }
}
