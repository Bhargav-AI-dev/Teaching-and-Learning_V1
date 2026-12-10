using System.Text;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Plain-language mission text and feedback for the free-play levels (speeding up, constant speed, slowing down).</summary>
    public static class ArFreePlayFeedback
    {
        public const string MassNote = "Mass does not change the answer in this simplified motion model.";

        static string N(double v, string f = "0") { return ArFailureFeedbackFormatter.Num(v, f); }

        /// <summary>The mission card text. A planned tip takes the place of the mass note, so the card keeps its size.</summary>
        public static string MissionCardBody(ArRocketMissionVariant v, string tip = null)
        {
            var sb = new StringBuilder();
            if (v.kind == ArMissionKind.Acceleration)
            {
                sb.Append("<color=#3FD8F0>MASS</color> ").Append(N(v.massKg)).Append(" kg      ");
                sb.Append("<color=#3FD8F0>TARGET HEIGHT</color> ").Append(N(v.targetHeight)).Append(" m      ");
                sb.Append("<color=#3FD8F0>BURN TIME</color> ").Append(N(v.durationSeconds)).Append(" s\n");
                sb.Append("The engine burns for ").Append(N(v.durationSeconds)).Append(" s and the speed rises steadily from rest to your launch velocity v. ");
                sb.Append("The rocket must be at the target height when the burn ends.\n");
                sb.Append("<color=#FFC928>distance = average speed \u00D7 time</color>   (speed in m/s)\n");
                sb.Append("<color=#FFC928>average speed = (0 + v) \u00F7 2,   so   v = 2 \u00D7 height \u00F7 time</color>\n");
                sb.Append(TipOrMassNote(tip));
            }
            else
            {
                sb.Append("<color=#3FD8F0>MASS</color> ").Append(N(v.massKg)).Append(" kg      ");
                sb.Append("<color=#3FD8F0>HOVER</color> ").Append(N(v.hoverAltitude)).Append(" m      ");
                sb.Append("<color=#3FD8F0>TARGET ALTITUDE</color> ").Append(N(v.targetHeight)).Append(" m\n");
                sb.Append("The rocket launches, then hovers with the engine fire on. Then it climbs at one constant speed for ").Append(N(v.durationSeconds)).Append(" s.\n");
                sb.Append("<color=#FFC928>distance = speed \u00D7 time,   so   speed = distance \u00F7 time</color>\n");
                sb.Append("Climb distance = target - hover = ").Append(N(v.targetHeight - v.hoverAltitude)).Append(" m.\n");
                sb.Append(TipOrMassNote(tip));
            }
            return sb.ToString();
        }

        static string TipOrMassNote(string tip) { return string.IsNullOrEmpty(tip) ? MassNote : "<color=#39E26A>" + tip + "</color>"; }

        public static string PickLine(ArRocketMissionVariant v, int pick)
        {
            return "YOUR PICK  <color=#FFC928>" + pick + " m/s</color>   (turn the VELOCITY DIAL)";
        }

        public static string HoverBody(ArRocketMissionVariant v, string tip = null)
        {
            return (string.IsNullOrEmpty(tip) ? "" : "<color=#39E26A>" + tip + "</color>\n") + "The rocket hovers at " + N(v.hoverAltitude) + " m with the engine fire on.\n"
                + "Climb " + N(v.targetHeight - v.hoverAltitude) + " m in " + N(v.durationSeconds) + " s:  speed = distance \u00F7 time.\n"
                + "Turn the VELOCITY DIAL, then press CLIMB.";
        }

        public static string LaunchSuccess(ArMissionResult r, ArRocketMissionVariant v, int pick)
        {
            var sb = new StringBuilder();
            sb.Append("Your rocket was <color=#39E26A>speeding up</color> steadily from 0 to ").Append(pick).Append(" m/s in ").Append(N(v.durationSeconds)).Append(" s.\n");
            sb.Append("Average speed = (0 + ").Append(pick).Append(") \u00F7 2 = ").Append(N(pick * 0.5, "0.#")).Append(" m/s.\n");
            sb.Append("Height = ").Append(N(pick * 0.5, "0.#")).Append(" \u00D7 ").Append(N(v.durationSeconds)).Append(" = ").Append(N(r.Distance)).Append(" m, the target height.\n");
            sb.Append(MassNote);
            return sb.ToString();
        }

        public static string LaunchFailure(ArMissionResult r, ArRocketMissionVariant v, int pick)
        {
            var sb = new StringBuilder();
            bool low = r.Outcome == ArMissionOutcome.FellShort;
            sb.Append(low ? "<color=#FF4B3A>Too low.</color> " : "<color=#FF4B3A>Too high.</color> ");
            sb.Append("At ").Append(pick).Append(" m/s the rocket was <color=#FFC928>speeding up</color> to ").Append(pick).Append(" m/s, average speed ").Append(N(pick * 0.5, "0.#")).Append(" m/s.\n");
            sb.Append("Height = ").Append(N(pick * 0.5, "0.#")).Append(" \u00D7 ").Append(N(v.durationSeconds)).Append(" = ").Append(N(r.Distance)).Append(" m, ");
            sb.Append(low ? "short of the " : "past the ").Append(N(v.targetHeight)).Append(" m target by ").Append(N(System.Math.Abs(v.targetHeight - r.Distance))).Append(" m.\n");
            sb.Append("Use v = 2 \u00D7 height \u00F7 time. ").Append(MassNote);
            return sb.ToString();
        }

        public static string ClimbSuccess(ArRocketMissionVariant v, double speed)
        {
            return "The rocket climbed at a <color=#39E26A>constant speed</color> of " + N(speed) + " m/s. The speed-time line is flat and the acceleration is 0.\n"
                + "Distance = speed \u00D7 time = " + N(speed) + " \u00D7 " + N(v.durationSeconds) + " = " + N(speed * v.durationSeconds) + " m, so it reached " + N(v.targetHeight) + " m.\n"
                + MassNote;
        }

        public static string AlertInfo(ArRocketMissionVariant v, double pick, double altitudeNow, double distanceLeft, double timeLeft)
        {
            return "Your " + N(pick) + " m/s climb will miss " + N(v.targetHeight) + " m.   Now at " + N(altitudeNow) + " m.\n"
                + "Distance left " + N(distanceLeft) + " m,  time left " + N(timeLeft) + " s.   Set the dial to  distance \u00F7 time  and press CLIMB,\nor answer the rescue question.";
        }

        public static string LandingSuccess(ArMissionResult r, ArRocketMissionVariant v)
        {
            return "The rocket was <color=#39E26A>slowing down</color>: the speed fell from +" + N(v.startSpeed) + " to +" + N(r.StageOneSpeed, "0.0") + " m/s, acceleration " + ArFailureFeedbackFormatter.Signed(r.StageOneAverageAcceleration) + " m/s\u00B2.\n"
                + "Touchdown " + N(r.ContactSpeed, "0.0") + " m/s, " + N(System.Math.Abs(r.ContactOffset), "0.0") + " m from the pad centre, tilt " + N(r.ContactTilt, "0.0") + " degrees.";
        }

        public static string LandingFailure(ArMissionResult r, ArRocketMissionVariant v)
        {
            var sb = new StringBuilder();
            sb.Append("<color=#FF4B3A>").Append(ArFailureFeedbackFormatter.Headline(r)).Append("</color>  ").Append(ArFailureFeedbackFormatter.Reason(r, v)).Append('\n');
            sb.Append("The rocket should be <color=#FFC928>slowing down</color> (negative acceleration on the downward axis) until touchdown.");
            return sb.ToString();
        }
    }
}