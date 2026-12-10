using System;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Authoritative motion clock. It only advances while a crossing is running and not paused, and it stops exactly
    /// on the crossing's end time, so the sum of the recorded intervals equals the data however the frames fall.
    /// </summary>
    public sealed class SkyBridgeSimulationClock : ISkyBridgeClock
    {
        double time, stopAt;
        bool running, paused;

        public double Time => time;
        public bool Running => running && !paused;
        public bool Paused => paused;
        public double StopAt => stopAt;

        public void Reset() { time = 0; stopAt = 0; running = false; }

        /// <summary>Starts advancing toward stopAt (the end of the current interval).</summary>
        public void RunUntil(double end)
        {
            if (end < time) throw new ArgumentOutOfRangeException(nameof(end), "Cannot run the clock backwards.");
            stopAt = end;
            running = end > time;
        }

        public void Pause() => paused = true;
        public void Resume() => paused = false;

        /// <summary>Advances by dt seconds; returns true on the step that reaches stopAt (clamped exactly).</summary>
        public bool Tick(double dt)
        {
            if (!running || paused || dt <= 0) return false;
            time += dt;
            if (time >= stopAt - 1e-9)
            {
                time = stopAt;
                running = false;
                return true;
            }
            return false;
        }
    }
}
