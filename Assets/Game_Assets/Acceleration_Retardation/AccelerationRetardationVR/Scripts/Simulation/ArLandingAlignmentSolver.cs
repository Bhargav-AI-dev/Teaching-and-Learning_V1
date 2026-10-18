using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Lateral alignment during the landing. It is completely independent of the vertical solver: it can never change the
    /// authoritative speed or distance. Positive offset means displaced toward +x (east) of the pad centre.
    /// </summary>
    public sealed class ArLandingAlignmentSolver
    {
        public const double MaxLateralSpeed = 3.0;
        public const double ResponseTime = 0.4;
        public const double TiltDegreesPerMetrePerSecond = 3.0;
        public const double AssistGain = 1.2;
        public const double AssistMaxSpeedFraction = 0.8;

        public double Offset { get; private set; }
        public double LateralVelocity { get; private set; }
        public double TiltDegrees { get; private set; }

        public void Reset(double startOffset)
        {
            Offset = startOffset;
            LateralVelocity = 0.0;
            TiltDegrees = 0.0;
        }

        /// <param name="dt">Fixed step in seconds.</param>
        /// <param name="input">Lateral command -1..1.</param>
        /// <param name="assist">Optional automatic alignment assistance.</param>
        /// <param name="crosswind">Deterministic constant lateral drift speed (m/s).</param>
        public void Step(double dt, double input, bool assist, double crosswind)
        {
            if (input < -1.0) input = -1.0; else if (input > 1.0) input = 1.0;
            double target = input * MaxLateralSpeed + crosswind;
            if (assist)
            {
                double limit = MaxLateralSpeed * AssistMaxSpeedFraction;
                double pull = -Offset * AssistGain;
                if (pull > limit) pull = limit; else if (pull < -limit) pull = -limit;
                target += pull;
            }
            double blend = Math.Min(1.0, dt / ResponseTime);
            double vNext = LateralVelocity + (target - LateralVelocity) * blend;
            Offset += (LateralVelocity + vNext) * 0.5 * dt;
            LateralVelocity = vNext;
            TiltDegrees = Math.Abs(vNext) * TiltDegreesPerMetrePerSecond;
        }
    }
}
