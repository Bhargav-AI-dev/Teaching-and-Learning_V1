using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Headless mission runner: the same solver, alignment solver and evaluators as the live simulation, driven by a
    /// script instead of a lever. Used by the data validator and the tests (reachability, boundary and regression checks).
    /// </summary>
    public static class ArMissionScriptRunner
    {
        public sealed class RunResult
        {
            public ArMissionResult Result;
            public List<ArTelemetrySample> Samples = new List<ArTelemetrySample>();
            public ArRocketMotionState FinalState;
            public int Steps;
        }

        /// <param name="script">Returns the lever command for the state reached so far.</param>
        public static RunResult Run(ArRocketMissionDefinition definition, ArRocketMissionVariant variant,
            Func<ArRocketMotionState, ArRocketControlCommand> script, bool assist = true, int maxSteps = 4000, double dt = ArRocketKinematicsSolver.DefaultStep)
        {
            var run = new RunResult();
            var evaluator = ArMissionEvaluatorFactory.Create(variant.kind);
            evaluator.Begin(variant);
            var align = new ArLandingAlignmentSolver();
            align.Reset(variant.kind == ArMissionKind.Landing ? variant.startLateralOffset : 0.0);
            var state = ArRocketMotionState.Initial(variant.startSpeed);
            var first = Sample(variant, evaluator, state, 0f, align);
            run.Samples.Add(first);
            evaluator.Evaluate(first);
            for (int i = 0; i < maxSteps && !evaluator.IsFinished; i++)
            {
                var cmd = script(state);
                double a = ArMissionControlMapper.NetAcceleration(definition, variant, cmd);
                state = ArRocketKinematicsSolver.Step(state, a, dt);
                if (variant.kind == ArMissionKind.Landing) align.Step(dt, cmd.Lateral, assist, variant.crosswindSpeed);
                var s = Sample(variant, evaluator, state, variant.kind == ArMissionKind.Landing ? cmd.Brake : cmd.Throttle, align);
                run.Samples.Add(s);
                evaluator.Evaluate(s);
                run.Steps++;
            }
            run.FinalState = state;
            run.Result = evaluator.Result;
            return run;
        }

        static ArTelemetrySample Sample(ArRocketMissionVariant v, ArIMissionEvaluator e, ArRocketMotionState s, float input, ArLandingAlignmentSolver align)
        {
            return new ArTelemetrySample(s.Time, s.Distance, s.Speed, s.Acceleration, input, e.SegmentAt(s.Time), e.BandStateFor(s.Speed, s.Acceleration),
                ArRocketSimulationController.WorldPosition(v, Vector3.zero, s.Distance, align.Offset), align.Offset, align.TiltDegrees, v.variantId);
        }

        /// <summary>A competent learner: steady lever for the target acceleration, neutral for cruise, and a flare in the final approach.</summary>
        public static Func<ArRocketMotionState, ArRocketControlCommand> PerfectScript(ArRocketMissionDefinition definition, ArRocketMissionVariant variant)
        {
            const double FlareContactSpeed = 1.0;
            switch (variant.kind)
            {
                case ArMissionKind.Acceleration:
                    {
                        float lever = (float)ArMissionControlMapper.LeverForAcceleration(definition, variant, variant.targetAcceleration);
                        return s => new ArRocketControlCommand(lever, 0f, 0f);
                    }
                case ArMissionKind.Cruise:
                    {
                        float lever = (float)ArMissionControlMapper.LeverForAcceleration(definition, variant, variant.targetAcceleration);
                        return s => new ArRocketControlCommand(s.Time + 1e-9 < variant.durationSeconds ? lever : 0f, 0f, 0f);
                    }
                default:
                    {
                        float brake = (float)ArMissionControlMapper.LeverForAcceleration(definition, variant, variant.targetAcceleration);
                        double padPlane = variant.LandingStartDistance;
                        float flare = -1f;
                        return s =>
                        {
                            if (s.Time + 1e-9 < variant.durationSeconds) return new ArRocketControlCommand(0f, brake, 0f);
                            if (flare < 0f)
                            {
                                double remaining = Math.Max(0.5, padPlane - s.Distance);
                                double needed = (FlareContactSpeed * FlareContactSpeed - s.Speed * s.Speed) / (2.0 * remaining);
                                double lever = ArMissionControlMapper.LeverForAcceleration(definition, variant, needed);
                                flare = double.IsNaN(lever) ? 1f : (float)lever;
                            }
                            return new ArRocketControlCommand(0f, flare, 0f);
                        };
                    }
            }
        }
    }
}
