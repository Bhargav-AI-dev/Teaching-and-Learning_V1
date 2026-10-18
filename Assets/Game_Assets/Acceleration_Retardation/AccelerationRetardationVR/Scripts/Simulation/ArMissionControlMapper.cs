using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Maps the abstract lever command to net along-path acceleration for each mission kind.</summary>
    public static class ArMissionControlMapper
    {
        /// <summary>Lever dead zone around the neutral / start detent.</summary>
        public const double NeutralDeadZone = 0.04;

        /// <summary>Net along-path acceleration in m/s^2 for the command.</summary>
        public static double NetAcceleration(ArRocketMissionDefinition definition, ArRocketMissionVariant variant, in ArRocketControlCommand command)
        {
            double forward = definition != null ? definition.throttleMaxForward : 6.0;
            double trim = definition != null ? definition.throttleMaxTrim : 3.0;
            return NetAcceleration(variant.kind, forward, trim, variant, command);
        }

        public static double NetAcceleration(ArMissionKind kind, double forward, double trim, ArRocketMissionVariant variant, in ArRocketControlCommand command)
        {
            switch (kind)
            {
                case ArMissionKind.Acceleration:
                    {
                        double t = command.Throttle;
                        return t <= NeutralDeadZone ? 0.0 : t * forward;
                    }
                case ArMissionKind.Cruise:
                    {
                        double t = command.Throttle;
                        if (Math.Abs(t) <= NeutralDeadZone) return 0.0;
                        return t > 0.0 ? t * forward : t * trim;
                    }
                default:
                    // Landing: net path acceleration = gravity contribution - reverse thrust (+s points down).
                    return variant.gravityContribution - command.Brake * variant.reverseThrustMax;
            }
        }

        /// <summary>Lever position (0..1 or -1..1 / brake 0..1) that produces the requested acceleration, or NaN if out of range.</summary>
        public static double LeverForAcceleration(ArRocketMissionDefinition definition, ArRocketMissionVariant variant, double acceleration)
        {
            double forward = definition != null ? definition.throttleMaxForward : 6.0;
            double trim = definition != null ? definition.throttleMaxTrim : 3.0;
            switch (variant.kind)
            {
                case ArMissionKind.Acceleration:
                    return acceleration < 0.0 || acceleration > forward ? double.NaN : acceleration / forward;
                case ArMissionKind.Cruise:
                    if (acceleration > forward || acceleration < -trim) return double.NaN;
                    return acceleration >= 0.0 ? acceleration / forward : acceleration / trim;
                default:
                    {
                        double b = (variant.gravityContribution - acceleration) / variant.reverseThrustMax;
                        return b < 0.0 || b > 1.0 ? double.NaN : b;
                    }
            }
        }
    }
}
