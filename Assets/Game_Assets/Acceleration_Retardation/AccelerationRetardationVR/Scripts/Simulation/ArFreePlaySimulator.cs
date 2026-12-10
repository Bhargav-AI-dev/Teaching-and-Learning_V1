using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Headless runs of the free-play levels with the same solver and evaluators as the live simulation (no engine objects). Used by the data
    /// validator and the tests to prove that exactly the documented dial value succeeds and that the Level 2 alert and fix behave as designed.
    /// </summary>
    public static class ArFreePlaySimulator
    {
        public sealed class ClimbRun
        {
            public bool AlertTriggered;
            public double AltitudeAtAlert;
            public double FinalAltitude;
            public double RecoverySpeed;
            public bool RecoveryOnDial;
            public bool Success;
            public double HoverAltitude;
            public double LaunchSpeedAtEnd;
            public double Elapsed;
        }

        static ArTelemetrySample Sample(ArRocketMissionVariant v, ArIMissionEvaluator e, ArRocketMotionState s)
        {
            return new ArTelemetrySample(s.Time, s.Distance, s.Speed, s.Acceleration, 0f, e.SegmentAt(s.Time), ArBandState.None, Vector3.zero, 0.0, 0.0, v.variantId);
        }

        /// <summary>Level 1: uniform acceleration from rest at v / t for the burn time, then the evaluator judges the height.</summary>
        public static ArMissionResult RunLaunch(ArRocketMissionVariant v, double velocity, List<ArTelemetrySample> samples = null, double dt = ArRocketKinematicsSolver.DefaultStep)
        {
            var e = ArMissionEvaluatorFactory.Create(ArMissionKind.Acceleration);
            e.Begin(v);
            var state = ArRocketMotionState.Initial(0.0);
            double a = ArFreePlayRules.L1Acceleration(velocity, v.durationSeconds);
            var first = Sample(v, e, state);
            e.Evaluate(first);
            if (samples != null) samples.Add(first);
            for (int i = 0; i < 20000 && !e.IsFinished; i++)
            {
                state = ArRocketKinematicsSolver.Step(state, state.Time + 1e-9 < v.durationSeconds ? a : 0.0, dt);
                var s = Sample(v, e, state);
                e.Evaluate(s);
                if (samples != null) samples.Add(s);
            }
            return e.Result;
        }

        /// <summary>
        /// Level 2: launch autopilot, hover, climb at <paramref name="pick"/>; when the pick is wrong the rocket slows to a stop at the check
        /// time and the speed is optionally fixed to distance left / time left (the same numbers the card shows). Speeds change smoothly.
        /// </summary>
        public static ClimbRun RunClimb(ArRocketMissionVariant v, double pick, bool applyFix, double dt = ArRocketKinematicsSolver.DefaultStep)
        {
            var run = new ClimbRun();
            var state = ArRocketMotionState.Initial(0.0);
            int guard = 0;
            while (state.Time + 1e-9 < ArFreePlayRules.L2LaunchSeconds && guard++ < 100000)
            {
                double t = state.Time + 1e-9;
                double a = t < ArFreePlayRules.L2RampSeconds ? ArFreePlayRules.L2LaunchAcceleration
                    : (t < ArFreePlayRules.L2RampSeconds + ArFreePlayRules.L2CruiseSeconds ? 0.0 : -ArFreePlayRules.L2LaunchAcceleration);
                state = ArRocketKinematicsSolver.Step(state, a, dt);
            }
            run.LaunchSpeedAtEnd = state.Speed;
            state = new ArRocketMotionState(state.StepIndex, state.Time, state.Distance, 0.0, 0.0);
            run.HoverAltitude = state.Distance;
            // As the live flow: every speed change takes SpeedChangeSeconds, centred on the lesson's moment.
            double half = ArFreePlayRules.SpeedChangeSeconds * 0.5;
            double rampStart = state.Time, rampFrom = 0.0, rampTo = pick;
            double climbStart = state.Time + half;
            double climbEnd = climbStart + v.durationSeconds;
            bool alertPending = ArFreePlayRules.L2NeedsAlert(pick, v);
            bool stopping = false;
            run.RecoverySpeed = ArFreePlayRules.L2RecoverySpeed(pick, v);
            run.RecoveryOnDial = ArFreePlayRules.IsOnDial(run.RecoverySpeed, v);
            guard = 0;
            while (guard++ < 200000)
            {
                double a = ArFreePlayRules.SpeedChangeAcceleration(state.Time + 1e-9, rampStart, rampFrom, rampTo);
                state = ArRocketKinematicsSolver.Step(state, a, dt);
                double t = state.Time + 1e-9;
                double stopAt = alertPending ? climbStart + ArFreePlayRules.L2AlertTime(v) : climbEnd;
                if (!stopping && t >= stopAt - half)
                {
                    stopping = true;
                    rampStart = state.Time; rampFrom = state.Speed; rampTo = 0.0;
                }
                else if (stopping && t >= stopAt + half)
                {
                    stopping = false;
                    state = new ArRocketMotionState(state.StepIndex, state.Time, state.Distance, 0.0, 0.0);
                    if (!alertPending) break;
                    alertPending = false;
                    run.AlertTriggered = true;
                    run.AltitudeAtAlert = state.Distance;
                    if (!applyFix) { run.FinalAltitude = state.Distance; run.Elapsed = state.Time; return run; }
                    rampStart = state.Time; rampFrom = 0.0; rampTo = run.RecoverySpeed;
                    climbEnd = state.Time + half + ArFreePlayRules.L2TimeLeft(v);
                }
            }
            run.FinalAltitude = state.Distance;
            run.Elapsed = state.Time;
            run.Success = Math.Abs(state.Distance - v.targetHeight) <= v.heightTolerance;
            return run;
        }
    }
}