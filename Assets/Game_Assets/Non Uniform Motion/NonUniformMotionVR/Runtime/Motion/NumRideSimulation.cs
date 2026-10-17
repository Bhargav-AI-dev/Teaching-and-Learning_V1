using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// The one fixed-step ride loop. The live <see cref="NumCoasterController"/>, the editor variant validator and the
    /// tests all run this class, so the numbers they produce are identical for the same variant.
    /// </summary>
    public sealed class NumRideSimulation
    {
        public const string LiftSectionId = "lift";
        public const string HoldSectionId = "hold";
        public const float HoldBrakeLength = 14f;

        readonly NumTrackPath path;
        readonly NumPhysicsSettings physics;
        readonly NumLevelVariant variant;
        readonly NumMotionParameters parameters;
        readonly List<NumCheckpointDefinition> checkpoints;
        readonly float liftStart;
        readonly float liftAcceleration;
        readonly float holdStart;
        int nextCheckpoint;
        bool pauseFired;

        public NumMotionState State;
        public float PreviousDistance { get; private set; }
        public float PreviousSpeed { get; private set; }
        public int StepIndex { get; private set; }
        public float StartDistance { get; }
        public float EndDistance { get; }
        public bool HoldAtEnd { get; }
        public float PauseDistance { get; set; } = -1f;
        public bool Finished { get; private set; }
        public bool Emergency { get; set; }
        public NumStepResult LastStep { get; private set; }
        public float FixedStep => physics.fixedStep;
        public int StepsPerSample => physics.StepsPerSample;
        public string VariantId => variant != null ? variant.variantId : "";
        public NumMotionParameters Parameters => parameters;
        public int SafetyMinimumSteps { get; private set; }

        public NumRideSimulation(NumTrackPath path, NumPhysicsSettings physics, NumLevelVariant variant, float timeScale = 1f)
            : this(path, physics, variant, variant.startDistance, variant.endDistance, variant.startSpeed, variant.holdAtEnd, timeScale) { }

        public NumRideSimulation(NumTrackPath path, NumPhysicsSettings physics, NumLevelVariant variant, float start, float end, float startSpeed, bool hold, float timeScale = 1f)
        {
            this.path = path;
            this.physics = physics;
            this.variant = variant;
            parameters = NumMotionParameters.From(physics, variant, timeScale);
            StartDistance = start;
            EndDistance = end;
            HoldAtEnd = hold;
            var lift = path.FindSection(LiftSectionId);
            liftStart = lift != null ? lift.startDistance : -1f;
            liftAcceleration = lift != null ? lift.maxControlledAcceleration : 0f;
            checkpoints = new List<NumCheckpointDefinition>();
            float lastCp = start;
            if (variant != null)
                foreach (var c in variant.checkpoints)
                    if (c.distance >= start && c.distance <= end) { checkpoints.Add(c); lastCp = Mathf.Max(lastCp, c.distance); }
            checkpoints.Sort((a, b) => a.distance.CompareTo(b.distance));
            float holdLength = variant != null && variant.holdBrakeLength > 0f ? variant.holdBrakeLength : HoldBrakeLength;
            holdStart = Mathf.Max(end - holdLength, lastCp + 0.5f);
            State = new NumMotionState { time = 0f, distance = start, speed = startSpeed * parameters.timeScale };
            PreviousDistance = start;
            PreviousSpeed = State.speed;
            while (nextCheckpoint < checkpoints.Count && checkpoints[nextCheckpoint].distance < start) nextCheckpoint++;
        }

        public IReadOnlyList<NumCheckpointDefinition> Checkpoints => checkpoints;

        /// <summary>Section id at a distance, including the variant's lift release point and the hold brake.</summary>
        public string SectionIdAt(float d)
        {
            if (HoldAtEnd && d >= holdStart && d <= EndDistance + 0.01f) return HoldSectionId;
            if (variant != null && liftStart >= 0f && d >= liftStart && d < variant.liftEndDistance) return LiftSectionId;
            var s = path.SectionAt(d);
            if (s == null) return "track";
            if (s.id == LiftSectionId) return "climb";
            return s.id;
        }

        public NumStepInput InputAt(float d)
        {
            var f = path.Evaluate(d);
            var input = new NumStepInput { tangentY = f.tangent.y, assessed = true, stopRemaining = -1f, emergency = Emergency };
            bool inLift = variant != null && liftStart >= 0f && d >= liftStart && d < variant.liftEndDistance;
            var s = path.SectionAt(d);
            if (inLift)
            {
                input.controlled = true;
                input.controlledSpeed = variant.liftSpeed;
                input.controlledAcceleration = liftAcceleration;
                input.assessed = false;
            }
            else if (s != null)
            {
                if (s.kind.IsPowered() && s.id != LiftSectionId)
                {
                    input.controlled = true;
                    input.controlledSpeed = s.controlledSpeed;
                    input.controlledAcceleration = s.maxControlledAcceleration;
                    input.assessed = false;
                }
                else if (s.kind.IsBrake())
                {
                    input.brakeDeceleration = variant != null ? variant.brakeDeceleration : s.brakeDeceleration;
                }
                if (s.id != LiftSectionId) input.assessed &= s.assessed;
            }
            if (HoldAtEnd && d >= holdStart)
            {
                input.stopRemaining = Mathf.Max(0f, EndDistance - d);
                input.controlled = false;
            }
            return input;
        }

        public NumMotionSample Sample()
        {
            return MakeSample(State.time, State.distance, State.speed, State.acceleration);
        }

        public NumMotionSample MakeSample(float time, float distance, float speed, float acceleration)
        {
            var f = path.Evaluate(distance);
            return new NumMotionSample
            {
                time = time,
                distance = distance,
                position = f.position,
                speed = speed,
                longitudinalAcceleration = acceleration,
                velocity = f.tangent * speed,
                tangent = f.tangent,
                sectionId = SectionIdAt(distance),
                variantId = VariantId
            };
        }

        /// <summary>Advances one fixed step. Adds crossed checkpoints (interpolated instantaneous samples) to the list,
        /// returns true when a 10 Hz sample is due.</summary>
        public bool Step(List<NumCheckpointResult> crossed, out bool pauseReached)
        {
            pauseReached = false;
            if (Finished) return false;
            PreviousDistance = State.distance;
            PreviousSpeed = State.speed;
            var input = InputAt(State.distance);
            var r = NumLongitudinalMotionModel.Step(State, input, parameters, physics.fixedStep);
            if (r.safetyMinimumApplied) SafetyMinimumSteps++;
            LastStep = r;
            State = r.state;
            StepIndex++;
            while (nextCheckpoint < checkpoints.Count && checkpoints[nextCheckpoint].distance <= State.distance)
            {
                var c = checkpoints[nextCheckpoint++];
                float span = State.distance - PreviousDistance;
                float t = span > 1e-6f ? Mathf.Clamp01((c.distance - PreviousDistance) / span) : 1f;
                float time = State.time - physics.fixedStep * (1f - t);
                float speed = Mathf.Lerp(PreviousSpeed, State.speed, t);
                crossed?.Add(new NumCheckpointResult { checkpointId = c.id, title = c.title, captured = true, sample = MakeSample(time, c.distance, speed, State.acceleration) });
            }
            if (!pauseFired && PauseDistance >= 0f && State.distance >= PauseDistance)
            {
                pauseFired = true;
                pauseReached = true;
            }
            if (State.distance >= EndDistance - 0.0005f && (!HoldAtEnd || State.speed <= 0.001f || State.distance >= EndDistance))
            {
                if (HoldAtEnd) { State.speed = 0f; State.distance = Mathf.Min(State.distance, EndDistance); }
                Finished = true;
            }
            if (!Finished && HoldAtEnd && State.distance >= holdStart && State.speed <= 0.05f && EndDistance - State.distance < 0.5f)
            {
                State.distance = EndDistance; State.speed = 0f; Finished = true;
            }
            if (Emergency && State.speed <= 0.0001f) Finished = true;
            if (State.speed <= 0f && !Finished && !input.controlled && InputAt(State.distance).stopRemaining < 0f && StepIndex > 10)
            {
                // a stall on an assessed section ends the run; validation rejects variants that do this
                Finished = true;
                Stalled = true;
            }
            return StepIndex % physics.StepsPerSample == 0;
        }

        public bool Stalled { get; private set; }

        /// <summary>Runs the whole segment headlessly (editor validation and tests).</summary>
        public NumRideRun RunToEnd(float maxSeconds = 240f)
        {
            var run = new NumRideRun();
            run.samples.Add(Sample());
            var crossed = new List<NumCheckpointResult>();
            int maxSteps = Mathf.CeilToInt(maxSeconds / physics.fixedStep);
            for (int i = 0; i < maxSteps && !Finished; i++)
            {
                bool due = Step(crossed, out bool pause);
                if (pause) run.pauseSample = Sample();
                if (due || Finished) run.samples.Add(Sample());
                // the final snap onto the stop point is not a ride acceleration
                if (!Finished)
                {
                    float acc = Mathf.Abs(LastStep.state.acceleration) / Mathf.Max(1e-4f, parameters.timeScale * parameters.timeScale);
                    run.maxAcceleration = Mathf.Max(run.maxAcceleration, acc);
                }
            }
            run.checkpoints.AddRange(crossed);
            run.finished = Finished && !Stalled;
            run.stalled = Stalled;
            run.safetyMinimumSteps = SafetyMinimumSteps;
            run.finalSample = Sample();
            return run;
        }
    }
}