using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// The physics rules of the free-play levels, kept as plain functions so the mission data, the evaluators and the tests share one
    /// definition. Everything is at the NCERT Class 9 "motion" level: distance = speed x time, average speed = distance / time and, for
    /// uniform acceleration from rest, average speed = (0 + v) / 2. Mass never enters the formulas.
    /// </summary>
    public static class ArFreePlayRules
    {
        /// <summary>Tolerance on the dial answer when comparing with a computed value.</summary>
        public const double Epsilon = 1e-9;
        /// <summary>Level 2 launch autopilot: speed up at this acceleration (m/s^2) ...</summary>
        public const double L2LaunchAcceleration = 10.0;
        /// <summary>... for this many seconds (0 to 40 m/s, 80 m), ...</summary>
        public const double L2RampSeconds = 4.0;
        /// <summary>... then hold the speed (40 m/s) for this many seconds (80 m), ...</summary>
        public const double L2CruiseSeconds = 2.0;
        /// <summary>... then slow down at the same rate until the rocket hovers (80 m).</summary>
        public const double L2BrakeSeconds = 4.0;
        /// <summary>Total time of the launch autopilot and the hover altitude it ends at.</summary>
        public const double L2LaunchSeconds = L2RampSeconds + L2CruiseSeconds + L2BrakeSeconds;
        public const double L2HoverAltitude = 240.0;
        /// <summary>The alert countdown and the rescue question time limit, seconds.</summary>
        public const double RescueSeconds = 10.0;
        public const int ChancesPerLevel = 2;
        /// <summary>Slowing due to gravity once the engine is off (m/s^2, NCERT value).</summary>
        public const double Gravity = 9.8;
        /// <summary>
        /// Level 2 speed changes (climb start, the alert stop, the fix, the stop at the target) take this long instead of happening in one
        /// frame. The change is spread evenly and centred on the moment the lesson's numbers use, so the rocket covers exactly the distance
        /// of an instant change: distance = speed x time stays exact.
        /// </summary>
        public const double SpeedChangeSeconds = 1.0;

        // ---------------------------------------------------------------- Level 1: uniform acceleration from rest
        /// <summary>v = 2 h / t: the launch velocity that reaches height h at the end of a burn of t seconds.</summary>
        public static double L1AnswerVelocity(double height, double seconds)
        {
            if (seconds <= 0.0) throw new ArgumentOutOfRangeException(nameof(seconds));
            return 2.0 * height / seconds;
        }

        /// <summary>h = (v / 2) x t: the height reached at the end of the burn when the speed rises steadily from 0 to v.</summary>
        public static double L1HeightReached(double velocity, double seconds)
        {
            return 0.5 * velocity * seconds;
        }

        /// <summary>The steady acceleration a = v / t that takes the rocket from rest to v in t seconds.</summary>
        public static double L1Acceleration(double velocity, double seconds)
        {
            return velocity / seconds;
        }

        public static ArMissionOutcome ClassifyL1(double velocity, ArRocketMissionVariant mission)
        {
            double err = L1HeightReached(velocity, mission.durationSeconds) - mission.targetHeight;
            if (Math.Abs(err) <= mission.heightTolerance) return ArMissionOutcome.Success;
            return err < 0.0 ? ArMissionOutcome.FellShort : ArMissionOutcome.Overshot;
        }

        // ---------------------------------------------------------------- Level 2: constant-speed climb
        /// <summary>v = distance / time: the constant climb speed that covers the whole climb distance in the climb time.</summary>
        public static double L2AnswerVelocity(ArRocketMissionVariant m)
        {
            return (m.targetHeight - m.hoverAltitude) / m.durationSeconds;
        }

        public static double L2ClimbDistance(ArRocketMissionVariant m) { return m.targetHeight - m.hoverAltitude; }

        public static double L2AlertTime(ArRocketMissionVariant m) { return m.durationSeconds * m.alertFraction; }

        public static bool L2NeedsAlert(double velocity, ArRocketMissionVariant m)
        {
            return Math.Abs(velocity - L2AnswerVelocity(m)) > Epsilon;
        }

        public static double L2AltitudeAtAlert(double velocity, ArRocketMissionVariant m)
        {
            return m.hoverAltitude + velocity * L2AlertTime(m);
        }

        public static double L2DistanceLeft(double velocity, ArRocketMissionVariant m)
        {
            return m.targetHeight - L2AltitudeAtAlert(velocity, m);
        }

        public static double L2TimeLeft(ArRocketMissionVariant m) { return m.durationSeconds - L2AlertTime(m); }

        /// <summary>The speed that fixes the climb from the alert point: distance left / time left.</summary>
        public static double L2RecoverySpeed(double velocity, ArRocketMissionVariant m)
        {
            return L2DistanceLeft(velocity, m) / L2TimeLeft(m);
        }

        /// <summary>Acceleration at time <paramref name="t"/> of a speed change from <paramref name="from"/> to <paramref name="to"/> that begins at <paramref name="start"/>.</summary>
        public static double SpeedChangeAcceleration(double t, double start, double from, double to)
        {
            return t >= start && t < start + SpeedChangeSeconds ? (to - from) / SpeedChangeSeconds : 0.0;
        }

        public static bool IsOnDial(double value, ArRocketMissionVariant m)
        {
            if (value < m.dialMin - Epsilon || value > m.dialMax + Epsilon) return false;
            double steps = (value - m.dialMin) / m.dialStep;
            return Math.Abs(steps - Math.Round(steps)) < 1e-6;
        }

        public static bool IsMultipleOf(double value, int step)
        {
            double q = value / step;
            return Math.Abs(q - Math.Round(q)) < 1e-6;
        }

        /// <summary>Dial maximum that keeps every alert recovery speed on the dial: 2 x answer - dialMin.</summary>
        public static int L2DialMaxFor(double answer, int dialMin)
        {
            return (int)Math.Round(2.0 * answer - dialMin);
        }

        // ---------------------------------------------------------------- shared wording
        public static string TrendWordForAcceleration(double acceleration)
        {
            if (acceleration > 0.25) return "speeding up";
            if (acceleration < -0.25) return "slowing down";
            return "constant speed";
        }
    }
}