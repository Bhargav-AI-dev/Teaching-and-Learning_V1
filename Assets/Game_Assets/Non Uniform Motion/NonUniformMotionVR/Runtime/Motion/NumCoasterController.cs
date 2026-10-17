using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Moves the cart kinematically along the authored path using <see cref="NumRideSimulation"/> on an educational
    /// fixed-step clock. The clock stops while paused, so motion and graph sampling pause together. Rendering
    /// interpolates between the last two steps; no player input reaches the motion.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class NumCoasterController : MonoBehaviour
    {
        public NumTrackPath path;
        public NumPhysicsSettings physics;
        public NumMotionRecorder recorder;
        public Transform cartRoot;
        [Tooltip("Trailing cars of the same train, placed this many metres behind the front car.")]
        public Transform[] trailingCars = new Transform[0];
        public float carSpacing = 3.2f;
        [Tooltip("Comfort: banking shown on the cart is limited to this many degrees.")]
        public float visualBankCap = 22f;
        [Tooltip("Comfort: whole run slowed in time (1 = real time). Displayed values are those of the slowed motion.")]
        [Range(0.4f, 1f)] public float timeScale = 1f;

        NumRideSimulation sim;
        readonly List<NumCheckpointResult> crossed = new List<NumCheckpointResult>();
        float accumulator;
        float lastWholeSecond;
        bool userPaused, plannedPause, running;

        public event Action<NumCheckpointResult> CheckpointCrossed;
        public event Action<NumMotionSample> WholeSecondPassed;
        public event Action<NumMotionSample> PausePointReached;
        public event Action<bool> Finished; // true = completed segment, false = emergency/stall
        public event Action<string> SectionChanged;

        public NumRideSimulation Simulation => sim;
        public bool Running => running;
        public bool Paused => userPaused || plannedPause;
        public float Distance => sim != null ? sim.State.distance : 0f;
        public float Speed => sim != null ? sim.State.speed : 0f;
        public float SimTime => sim != null ? sim.State.time : 0f;
        public float VisualDistance { get; private set; }
        public string CurrentSectionId { get; private set; } = "";
        public NumLevelVariant Variant { get; private set; }
        public bool AutoAdvance { get; set; } = true;

        public void Begin(NumLevelVariant variant, float start, float end, float startSpeed, bool hold, float pauseDistance = -1f)
        {
            Variant = variant;
            sim = new NumRideSimulation(path, physics, variant, start, end, startSpeed, hold, timeScale) { PauseDistance = pauseDistance };
            accumulator = 0f;
            lastWholeSecond = 0f;
            userPaused = plannedPause = false;
            running = true;
            recorder.ResetRecording(variant != null ? variant.variantId : "");
            var s0 = sim.Sample();
            recorder.Record(s0);
            CurrentSectionId = s0.sectionId;
            VisualDistance = start;
            Place(start);
        }

        /// <summary>Stops the run and places the cart at a distance without simulating (resets and relocation).</summary>
        public void PlaceAt(float distance)
        {
            running = false;
            sim = null;
            VisualDistance = distance;
            Place(distance);
        }

        public void SetUserPaused(bool paused) { userPaused = paused; }
        public void ResumeFromPlannedPause() { plannedPause = false; }

        public void EmergencyStop()
        {
            if (sim == null || !running) return;
            sim.Emergency = true;
            userPaused = false;
            plannedPause = false;
        }

        void Update()
        {
            if (!AutoAdvance || !running || sim == null) return;
            if (Paused) { PlaceInterpolated(1f); return; }
            accumulator += Time.deltaTime;
            float dt = physics.fixedStep;
            int guard = 0;
            while (accumulator >= dt && running && !Paused && guard++ < 50)
            {
                accumulator -= dt;
                StepOnce();
            }
            if (guard >= 50) accumulator = 0f;
            PlaceInterpolated(Paused ? 1f : Mathf.Clamp01(accumulator / dt));
        }

        /// <summary>Advances the simulation by one fixed step (also used by tests).</summary>
        public void StepOnce()
        {
            if (sim == null || !running) return;
            crossed.Clear();
            bool due = sim.Step(crossed, out bool pause);
            var current = sim.Sample();
            recorder.SetCurrent(current);
            foreach (var c in crossed)
            {
                recorder.RecordCheckpoint(c);
                CheckpointCrossed?.Invoke(c);
            }
            if (due || sim.Finished) recorder.Record(current);
            if (current.sectionId != CurrentSectionId)
            {
                CurrentSectionId = current.sectionId;
                SectionChanged?.Invoke(CurrentSectionId);
            }
            if (current.time >= lastWholeSecond + 1f - 1e-4f)
            {
                lastWholeSecond += 1f;
                WholeSecondPassed?.Invoke(current);
            }
            if (pause)
            {
                plannedPause = true;
                PausePointReached?.Invoke(current);
            }
            if (sim.Finished)
            {
                running = false;
                PlaceInterpolated(1f);
                Finished?.Invoke(!sim.Emergency && !sim.Stalled);
            }
        }

        void PlaceInterpolated(float alpha)
        {
            if (sim == null) return;
            float d = Mathf.Lerp(sim.PreviousDistance, sim.State.distance, alpha);
            VisualDistance = d;
            Place(d);
        }

        void Place(float distance)
        {
            if (cartRoot == null || path == null) return;
            PlaceCar(cartRoot, distance);
            for (int i = 0; i < trailingCars.Length; i++) if (trailingCars[i] != null) PlaceCar(trailingCars[i], distance - carSpacing * (i + 1));
        }

        void PlaceCar(Transform car, float distance)
        {
            var f = path.Evaluate(distance);
            float bank = Mathf.Clamp(f.bankDegrees, -visualBankCap, visualBankCap);
            Vector3 flatUp = Vector3.up - f.tangent * Vector3.Dot(f.tangent, Vector3.up);
            flatUp = flatUp.sqrMagnitude > 1e-6f ? flatUp.normalized : f.up;
            Vector3 up = Quaternion.AngleAxis(-bank, f.tangent) * flatUp;
            car.SetPositionAndRotation(f.position, Quaternion.LookRotation(f.tangent, up));
        }
    }
}