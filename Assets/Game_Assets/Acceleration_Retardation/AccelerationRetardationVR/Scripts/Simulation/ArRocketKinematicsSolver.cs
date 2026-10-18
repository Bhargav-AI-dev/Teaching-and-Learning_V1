using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Deterministic one-dimensional fixed-step solver.
    /// vNext = max(0, v + a dt); distanceStep = (v + vNext)/2 dt (trapezoidal); average acceleration = (vFinal - vInitial)/elapsed.
    /// </summary>
    public static class ArRocketKinematicsSolver
    {
        /// <summary>Default educational step in seconds.</summary>
        public const double DefaultStep = 0.02;

        /// <summary>Advances one fixed step with the given net along-path acceleration (m/s^2).</summary>
        public static ArRocketMotionState Step(in ArRocketMotionState state, double netAcceleration, double dt)
        {
            if (dt <= 0.0) throw new ArgumentOutOfRangeException(nameof(dt), "time step must be positive");
            double unclamped = state.Speed + netAcceleration * dt;
            double vNext = unclamped < 0.0 ? 0.0 : unclamped;
            // Applied acceleration: the commanded value, or the value that actually brought the speed to zero.
            double applied = unclamped < 0.0 ? (vNext - state.Speed) / dt : netAcceleration;
            double distanceStep = (state.Speed + vNext) * 0.5 * dt;
            long index = state.StepIndex + 1;
            return new ArRocketMotionState(index, index * dt, state.Distance + distanceStep, vNext, applied);
        }

        /// <summary>(vFinal - vInitial) / elapsed. Returns 0 when elapsed is not positive.</summary>
        public static double AverageAcceleration(double vInitial, double vFinal, double elapsed)
        {
            return elapsed > 0.0 ? (vFinal - vInitial) / elapsed : 0.0;
        }

        /// <summary>Closed-form distance for constant acceleration, ignoring the zero clamp: v0 t + a t^2 / 2.</summary>
        public static double ConstantAccelerationDistance(double v0, double a, double t)
        {
            return v0 * t + 0.5 * a * t * t;
        }

        /// <summary>Closed-form final speed for constant acceleration, ignoring the zero clamp.</summary>
        public static double ConstantAccelerationSpeed(double v0, double a, double t)
        {
            return v0 + a * t;
        }

        /// <summary>Advances a number of steps with constant acceleration (used by tests and the data validator).</summary>
        public static ArRocketMotionState Run(in ArRocketMotionState start, double acceleration, int steps, double dt)
        {
            var s = start;
            for (int i = 0; i < steps; i++) s = Step(s, acceleration, dt);
            return s;
        }
    }
}
