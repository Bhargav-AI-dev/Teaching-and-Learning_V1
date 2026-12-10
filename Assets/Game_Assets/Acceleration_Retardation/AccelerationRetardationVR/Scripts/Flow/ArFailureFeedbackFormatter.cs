using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Builds evidence-based wording (formal, short) from raw results. Rounds only for display.</summary>
    public static class ArFailureFeedbackFormatter
    {
        const string Sq = "²";

        public static string Num(double v, string format = "0.0")
        {
            return v.ToString(format, CultureInfo.InvariantCulture);
        }

        /// <summary>Signed number with an explicit plus sign for positive values, e.g. +4.00 or -5.00.</summary>
        public static string Signed(double v, string format = "0.00")
        {
            string s = v.ToString(format, CultureInfo.InvariantCulture);
            double rounded;
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out rounded)) return s;
            if (rounded == 0.0) return 0.0.ToString(format, CultureInfo.InvariantCulture);
            return rounded > 0.0 ? "+" + s : s;
        }

        public static string Headline(ArMissionResult r)
        {
            switch (r.Outcome)
            {
                case ArMissionOutcome.Success: return "LEVEL COMPLETE";
                case ArMissionOutcome.Overspeed: return "OVERSPEED";
                case ArMissionOutcome.SpeedBelowTarget: return "TOO SLOW";
                case ArMissionOutcome.SpeedAboveTarget: return "TOO FAST";
                case ArMissionOutcome.AccelerationBandMissed: return "ACCELERATION NOT STEADY";
                case ArMissionOutcome.CruiseTimeout: return "CRUISE NOT HELD";
                case ArMissionOutcome.BrakedTooLate: return "NOT ENOUGH BRAKING";
                case ArMissionOutcome.StoppedAbovePad: return "STOPPED ABOVE THE PAD";
                case ArMissionOutcome.HardImpact: return "HARD IMPACT";
                case ArMissionOutcome.OffPad: return "MISSED THE PAD";
                case ArMissionOutcome.TiltExceeded: return "TILT TOO LARGE";
                case ArMissionOutcome.Timeout: return "FINAL APPROACH TIMED OUT";
                default: return "MISSION REVIEW";
            }
        }

        /// <summary>The actual failure reason in plain words.</summary>
        public static string Reason(ArMissionResult r, ArRocketMissionVariant v)
        {
            switch (r.Outcome)
            {
                case ArMissionOutcome.Overspeed:
                    return "The speed passed the safe limit of " + Num(v.overspeedThreshold, "0") + " m/s.";
                case ArMissionOutcome.SpeedBelowTarget:
                    return "The speed was below the target window at " + Num(r.StageBoundaryTime > 0 ? r.StageBoundaryTime : r.Elapsed) + " s.";
                case ArMissionOutcome.SpeedAboveTarget:
                    return "The speed was above the target window at " + Num(r.StageBoundaryTime > 0 ? r.StageBoundaryTime : r.Elapsed) + " s.";
                case ArMissionOutcome.AccelerationBandMissed:
                    return "The acceleration spent too little time inside the green band.";
                case ArMissionOutcome.CruiseTimeout:
                    return "The speed and acceleration were not held inside the cruise band for " + Num(v.holdSeconds) + " s in a row.";
                case ArMissionOutcome.BrakedTooLate:
                    return "The brake setting was too small: the rocket was still too fast when it reached the pad.";
                case ArMissionOutcome.StoppedAbovePad:
                    return "The rocket stopped above the pad and ran out of time.";
                case ArMissionOutcome.HardImpact:
                    return "Touchdown speed was above " + Num(v.maxTouchdownSpeed, "0") + " m/s.";
                case ArMissionOutcome.OffPad:
                    return "Touchdown was more than " + Num(v.maxPadOffset) + " m from the pad centre.";
                case ArMissionOutcome.TiltExceeded:
                    return "Tilt at touchdown was above " + Num(v.maxTiltDegrees, "0") + " degrees.";
                case ArMissionOutcome.Timeout:
                    return "The final approach used all " + Num(v.finalApproachTimeLimit, "0") + " s without touching down.";
                default:
                    return string.Empty;
            }
        }

        /// <summary>Target versus actual evidence lines (units included).</summary>
        public static List<string> Evidence(ArMissionResult r, ArRocketMissionVariant v)
        {
            var l = new List<string>();
            switch (v.kind)
            {
                case ArMissionKind.Acceleration:
                    l.Add("At " + Num(r.Elapsed) + " s your speed was " + Num(r.FinalSpeed) + " m/s.");
                    l.Add("Target speed: " + Num(v.targetSpeed - v.speedTolerance, "0") + " to " + Num(v.targetSpeed + v.speedTolerance, "0") + " m/s.");
                    l.Add("Measured average acceleration: " + Signed(r.AverageAcceleration) + " m/s" + Sq + ".");
                    l.Add("Target average acceleration: " + Signed(v.targetAcceleration) + " m/s" + Sq + ".");
                    l.Add("Time inside " + Signed(v.bandMin, "0") + " to " + Signed(v.bandMax, "0") + " m/s" + Sq + ": " + Num(r.BandOccupancy * 100.0, "0") + " percent (needed " + Num(v.minBandOccupancy * 100.0, "0") + ").");
                    l.Add("Peak speed: " + Num(r.PeakSpeed) + " m/s (limit " + Num(v.overspeedThreshold, "0") + ").");
                    break;
                case ArMissionKind.Cruise:
                    l.Add("At " + Num(v.durationSeconds) + " s your speed was " + Num(r.StageOneSpeed) + " m/s.");
                    l.Add("Target speed: " + Num(v.targetSpeed - v.cruiseHalfBand, "0") + " to " + Num(v.targetSpeed + v.cruiseHalfBand, "0") + " m/s.");
                    l.Add("Measured average acceleration: " + Signed(r.StageOneAverageAcceleration) + " m/s" + Sq + ".");
                    l.Add("Target average acceleration: " + Signed(v.targetAcceleration) + " m/s" + Sq + ".");
                    l.Add("Best constant-speed streak: " + Num(r.BestCruiseStreak) + " s of " + Num(v.holdSeconds) + " s.");
                    break;
                default:
                    l.Add("At " + Num(v.durationSeconds) + " s your speed was " + Signed(r.StageOneSpeed, "0.0") + " m/s.");
                    l.Add("Target speed: " + Num(v.qualificationMin, "0") + " to " + Num(v.qualificationMax, "0") + " m/s.");
                    l.Add("Measured average acceleration: " + Signed(r.StageOneAverageAcceleration) + " m/s" + Sq + ".");
                    l.Add("Target average acceleration: " + Signed(v.targetAcceleration) + " m/s" + Sq + ".");
                    if (r.TouchedDown)
                    {
                        l.Add("Touchdown speed: " + Num(r.ContactSpeed) + " m/s (limit " + Num(v.maxTouchdownSpeed, "0") + ").");
                        l.Add("Pad offset: " + Num(System.Math.Abs(r.ContactOffset)) + " m (limit " + Num(v.maxPadOffset) + ").");
                        l.Add("Tilt: " + Num(r.ContactTilt) + " degrees (limit " + Num(v.maxTiltDegrees, "0") + ").");
                    }
                    break;
            }
            return l;
        }

        /// <summary>One misconception-specific explanation.</summary>
        public static string Misconception(ArMissionResult r)
        {
            switch (r.Outcome)
            {
                case ArMissionOutcome.Overspeed:
                case ArMissionOutcome.SpeedAboveTarget:
                    return "A bigger push does not hold the speed: speed keeps growing by the acceleration every second until the push is reduced.";
                case ArMissionOutcome.SpeedBelowTarget:
                    return "A gentle push still gives a positive acceleration, but the speed only grows by that amount each second. A larger acceleration is needed.";
                case ArMissionOutcome.AccelerationBandMissed:
                    return "Steady acceleration needs a steady lever. Each second the speed changes by the acceleration, so a changing lever makes an uneven line.";
                case ArMissionOutcome.CruiseTimeout:
                    return "Zero acceleration does not mean zero speed. At constant speed in a straight line the rocket still moves, and the line on the graph is horizontal.";
                case ArMissionOutcome.BrakedTooLate:
                    return "Too little retardation: the speed did not fall enough. Work out a = (v - u) / t with the card's numbers and set that.";
                case ArMissionOutcome.StoppedAbovePad:
                    return "Too much braking stops the rocket in the air. Retardation reduces the speed, but the pad is still below: choose a smaller setting.";
                case ArMissionOutcome.HardImpact:
                    return "Touchdown speed matters: arriving faster than the limit is a hard impact even if the first braking stage was correct.";
                case ArMissionOutcome.OffPad:
                case ArMissionOutcome.TiltExceeded:
                    return "Sideways correction is separate from the speed. Make it early and gently so the rocket is upright and over the pad at contact.";
                case ArMissionOutcome.Timeout:
                    return "The final approach is also timed. Keep a slow but steady descent so the rocket reaches the pad.";
                default:
                    return string.Empty;
            }
        }

        /// <summary>Scaffold level 1..3 (one at a time) for the n-th consecutive failure.</summary>
        public static string Scaffold(int failureCount, ArMissionResult r, ArRocketMissionVariant v)
        {
            if (failureCount <= 1)
                return "Hint: acceleration is the change in velocity divided by the time taken. Watch how fast the speed changes each second.";
            if (failureCount == 2)
            {
                double v0 = r.InitialSpeed;
                double v1 = v.kind == ArMissionKind.Acceleration ? r.FinalSpeed : r.StageOneSpeed;
                double t = v.kind == ArMissionKind.Acceleration ? r.Elapsed : v.durationSeconds;
                double a = t > 0 ? (v1 - v0) / t : 0;
                return "Substitute the endpoints: a = (v final - v initial) / t = (" + Num(v1) + " - " + Num(v0) + ") / " + Num(t) + " = " + Signed(a) + " m/s" + Sq + ".";
            }
            return "Guided attempt: a ghost corridor is drawn on the graph and the lever detents are stronger.";
        }

        /// <summary>Equation on success: (final - initial) / time = average acceleration, with units.</summary>
        public static string Calculation(ArMissionResult r, ArRocketMissionVariant v)
        {
            double v0 = r.InitialSpeed;
            double v1 = v.kind == ArMissionKind.Acceleration ? r.FinalSpeed : r.StageOneSpeed;
            double t = v.kind == ArMissionKind.Acceleration ? r.Elapsed : v.durationSeconds;
            double a = t > 0 ? (v1 - v0) / t : 0;
            string f0 = v.kind == ArMissionKind.Landing ? Signed(v0, "0.0") : Num(v0);
            string f1 = v.kind == ArMissionKind.Landing ? Signed(v1, "0.0") : Num(v1);
            return "(" + f1 + " - " + f0 + ") / " + Num(t) + " = " + Signed(a) + " m/s" + Sq;
        }

        public static string TrendWord(double initialSpeed, double finalSpeed)
        {
            if (finalSpeed > initialSpeed + 0.5) return "RISE";
            if (finalSpeed < initialSpeed - 0.5) return "FALL";
            return "HORIZONTAL";
        }

        public static string PlainState(double acceleration)
        {
            if (acceleration > 0.25) return "SPEEDING UP";
            if (acceleration < -0.25) return "SLOWING DOWN";
            return "CONSTANT SPEED";
        }

        public static string BuildMultiline(IList<string> lines)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < lines.Count; i++) { if (i > 0) sb.Append('\n'); sb.Append(lines[i]); }
            return sb.ToString();
        }
    }
}
