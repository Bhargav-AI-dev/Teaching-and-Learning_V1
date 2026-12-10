using System;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// The single authoritative simulation. Advances the fixed-step solver, builds one telemetry sample per step, feeds the
    /// evaluator, records 10 Hz telemetry and publishes interpolation data. Everything shown (rocket, HUD, graph,
    /// evidence) is derived from these samples.
    /// </summary>
    public sealed class ArRocketSimulationController : MonoBehaviour
    {
        public ArSimulationClock clock;
        public ArTelemetryRecorder recorder;
        /// <summary>Optional automatic landing alignment (Level 3).</summary>
        public bool landingAssist = true;

        readonly ArLandingAlignmentSolver alignment = new ArLandingAlignmentSolver();
        ArRocketMissionDefinition definition;
        ArRocketMissionVariant variant;
        ArIMissionEvaluator evaluator;
        ArMissionResult result;
        Vector3 origin;
        ArRocketMotionState current;
        ArRocketMotionState previous;
        Vector3 currentPosition;
        Vector3 previousPosition;
        ArTelemetrySample lastSample;
        ArRocketControlCommand lastCommand;
        bool prepared;
        bool running;
        bool finished;
        bool coasting;
        double coastAcceleration;

        /// <summary>Free-play flight program for Levels 1 and 2: net acceleration for the state reached so far. Null uses the lever mapping (Level 3).</summary>
        public Func<ArRocketMotionState, double> accelerationProgram;
        /// <summary>Called after every fixed step (inside the step loop) so the flow can react on the exact step.</summary>
        public Action<ArRocketMotionState> stepHook;

        public event Action<ArTelemetrySample> SampleProduced;
        public event Action<ArMissionResult> MissionFinished;

        public bool IsPrepared { get { return prepared; } }
        public bool IsRunning { get { return running; } }
        public bool IsFinished { get { return finished; } }
        /// <summary>The judged rocket is still flying with the engine off (see <see cref="BeginCoast"/>).</summary>
        public bool IsCoasting { get { return coasting; } }
        public ArMissionResult Result { get { return result; } }
        public ArRocketMissionVariant Variant { get { return variant; } }
        public ArRocketMissionDefinition Definition { get { return definition; } }
        public ArIMissionEvaluator Evaluator { get { return evaluator; } }
        public ArLandingAlignmentSolver Alignment { get { return alignment; } }
        public ArRocketMotionState Current { get { return current; } }
        public ArRocketMotionState Previous { get { return previous; } }
        public ArTelemetrySample LastSample { get { return lastSample; } }
        public ArRocketControlCommand LastCommand { get { return lastCommand; } }
        public Vector3 Origin { get { return origin; } }
        public double FixedStep { get { return clock != null ? clock.fixedStep : ArRocketKinematicsSolver.DefaultStep; } }

        public bool Paused
        {
            get { return clock != null && clock.paused; }
            set { EnsureParts(); clock.paused = value; }
        }

        void EnsureParts()
        {
            if (clock == null) { clock = GetComponent<ArSimulationClock>(); if (clock == null) clock = gameObject.AddComponent<ArSimulationClock>(); }
            if (recorder == null) { recorder = GetComponent<ArTelemetryRecorder>(); if (recorder == null) recorder = gameObject.AddComponent<ArTelemetryRecorder>(); }
        }

        /// <summary>Resets solver, evaluator, recorder and clock together. The rocket sits at the start state; time does not run.</summary>
        public void Prepare(ArRocketMissionDefinition missionDefinition, ArRocketMissionVariant missionVariant, Vector3 worldOrigin)
        {
            if (missionVariant == null) throw new ArgumentNullException(nameof(missionVariant));
            EnsureParts();
            definition = missionDefinition;
            variant = missionVariant;
            origin = worldOrigin;
            evaluator = ArMissionEvaluatorFactory.Create(variant.kind);
            evaluator.Begin(variant);
            accelerationProgram = null;
            stepHook = null;
            result = null;
            clock.ResetClock();
            clock.paused = false;
            recorder.Configure(clock.fixedStep, 0);
            alignment.Reset(variant.kind == ArMissionKind.Landing ? variant.startLateralOffset : 0.0);
            current = ArRocketMotionState.Initial(variant.startSpeed);
            previous = current;
            currentPosition = WorldPosition(variant, origin, current.Distance, alignment.Offset);
            previousPosition = currentPosition;
            lastCommand = ArRocketControlCommand.Idle;
            finished = false;
            running = false;
            coasting = false;
            prepared = true;
            lastSample = BuildSample(current, lastCommand);
        }

        /// <summary>Begins active control: records the initial t = 0 sample and starts accepting steps.</summary>
        public void StartRun()
        {
            if (!prepared) throw new InvalidOperationException("Prepare must be called before StartRun");
            running = true;
            lastSample = BuildSample(current, lastCommand);
            evaluator.Evaluate(lastSample);
            recorder.Record(lastSample);
            if (SampleProduced != null) SampleProduced(lastSample);
        }

        /// <summary>Advances the simulation by frame time using the command from the input router.</summary>
        public void Tick(double frameDelta, in ArRocketControlCommand command)
        {
            if (coasting) { CoastSteps(clock.Advance(frameDelta)); return; }
            if (!running || finished) return;
            lastCommand = command;
            int steps = clock.Advance(frameDelta);
            for (int i = 0; i < steps; i++)
            {
                StepOnce(command);
                if (finished) break;
            }
        }

        /// <summary>Runs exactly one fixed step with the command (tests and the validator use this directly).</summary>
        public void StepOnce(in ArRocketControlCommand command)
        {
            if (!running || finished) return;
            double dt = clock.fixedStep;
            double accel = accelerationProgram != null ? accelerationProgram(current) : ArMissionControlMapper.NetAcceleration(definition, variant, command);
            var next = ArRocketKinematicsSolver.Step(current, accel, dt);
            if (variant.kind == ArMissionKind.Landing)
                alignment.Step(dt, command.Lateral, landingAssist, variant.crosswindSpeed);

            previous = current;
            previousPosition = currentPosition;
            current = next;
            currentPosition = WorldPosition(variant, origin, current.Distance, alignment.Offset);
            lastSample = BuildSample(current, command);

            evaluator.Evaluate(lastSample);
            recorder.RecordIfDue(current.StepIndex, lastSample);
            if (SampleProduced != null) SampleProduced(lastSample);

            if (stepHook != null && !evaluator.IsFinished) stepHook(current);
            if (evaluator.IsFinished) FinishNow();
        }

        void FinishNow()
        {
            if (finished) return;
            finished = true;
            running = false;
            result = evaluator.Result;
            recorder.Record(lastSample);
            clock.paused = true;
            if (MissionFinished != null) MissionFinished(result);
        }

        /// <summary>
        /// After a finished launch, lets the rocket fly on with the engine off: it keeps rising at the given (negative) acceleration until
        /// it stops at its highest point. The result is already decided, so these steps are not evaluated, recorded or graphed.
        /// </summary>
        public void BeginCoast(double acceleration)
        {
            if (!finished || current.Speed <= 0.0) return;
            coasting = true;
            coastAcceleration = acceleration;
            clock.paused = false;
        }

        /// <summary>Holds the rocket where it is (a fall or a new attempt takes over).</summary>
        public void StopCoast()
        {
            if (!coasting) return;
            coasting = false;
            clock.paused = true;
        }

        void CoastSteps(int steps)
        {
            for (int i = 0; i < steps && coasting; i++)
            {
                previous = current;
                previousPosition = currentPosition;
                current = ArRocketKinematicsSolver.Step(current, coastAcceleration, clock.fixedStep);
                currentPosition = WorldPosition(variant, origin, current.Distance, alignment.Offset);
                if (current.Speed > 0.0) continue;
                // highest point: the rocket is held there, so it reads as at rest
                current = new ArRocketMotionState(current.StepIndex, current.Time, current.Distance, 0.0, 0.0);
                StopCoast();
            }
        }

        /// <summary>Replaces the current speed at the current step (the engine throttles to a new constant speed, or the rocket holds). Distance and time are kept.</summary>
        public void SetSpeedImmediate(double speed)
        {
            if (!prepared) return;
            current = new ArRocketMotionState(current.StepIndex, current.Time, current.Distance, speed < 0.0 ? 0.0 : speed, 0.0);
            previous = current;
            previousPosition = currentPosition;
        }

        /// <summary>Ends a free-play run from the flow (Level 2). The evaluator builds the result from the last sample.</summary>
        public bool RequestFinish(bool success, ArMissionOutcome outcome)
        {
            if (!running || finished) return false;
            var f = evaluator as ArIExternallyFinishable;
            if (f == null) return false;
            f.ForceFinish(success, outcome);
            if (!evaluator.IsFinished) return false;
            FinishNow();
            return true;
        }

        /// <summary>Visual position interpolated between the last two fixed states.</summary>
        public Vector3 InterpolatedPosition()
        {
            float a = clock != null ? clock.Alpha : 1f;
            return Vector3.Lerp(previousPosition, currentPosition, running || coasting ? a : 1f);
        }

        public double InterpolatedSpeed()
        {
            float a = clock != null ? clock.Alpha : 1f;
            return previous.Speed + (current.Speed - previous.Speed) * (running || coasting ? a : 1f);
        }

        ArTelemetrySample BuildSample(in ArRocketMotionState s, in ArRocketControlCommand cmd)
        {
            float input = variant.kind == ArMissionKind.Landing ? cmd.Brake : cmd.Throttle;
            return new ArTelemetrySample(s.Time, s.Distance, s.Speed, s.Acceleration, input,
                evaluator.SegmentAt(s.Time), evaluator.BandStateFor(s.Speed, s.Acceleration),
                WorldPosition(variant, origin, s.Distance, alignment.Offset), alignment.Offset, alignment.TiltDegrees, variant.variantId);
        }

        /// <summary>Maps simulated metres to compressed display space. Vertical uses metresToWorldUnits; lateral is true scale.</summary>
        public static Vector3 WorldPosition(ArRocketMissionVariant v, Vector3 originPoint, double distance, double lateralOffset)
        {
            if (v.kind == ArMissionKind.Landing)
            {
                double remaining = Math.Max(0.0, v.LandingStartDistance - distance);
                return originPoint + new Vector3((float)lateralOffset, (float)(remaining * v.metresToWorldUnits), 0f);
            }
            return originPoint + new Vector3(0f, (float)(distance * v.metresToWorldUnits), 0f);
        }
    }
}
