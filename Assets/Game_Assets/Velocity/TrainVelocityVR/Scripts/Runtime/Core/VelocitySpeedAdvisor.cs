using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// The values a learner should set before a level starts, worked out from the variant's own distances so they
    /// are guaranteed to succeed. Level 2: speeds that keep the trains out of the crossing at the same time (the
    /// closer train goes first, the other arrives clearly later). Level 3: gentle speeds and when to press BRAKE so
    /// both trains stop before the red zone. Trains leave at their set speed (race start) and keep it until braked.
    /// </summary>
    public static class VelocitySpeedAdvisor
    {
        public struct Advice
        {
            public bool valid;
            public float speedA, speedB;
            /// <summary>Level 3: press BRAKE between these times after START (seconds).</summary>
            public float brakeFrom, brakeBy;
        }

        /// <summary>Required gap (s) between one train leaving the crossing and the other entering it.</summary>
        public const float CrossingMarginSeconds = 3f;
        /// <summary>Speeds above this are not suggested: slower trains are easier to watch.</summary>
        public const float ComfortSpeed = 12f;

        /// <summary>Times the train's body is inside [centre - half, centre + half] when it leaves 'start' at 'speed'.</summary>
        public static void CrossingWindow(float start, float speed, float centre, float half, float length, out float enter, out float exit)
        {
            enter = (centre - half - length * 0.5f - start) / speed;
            exit = (centre + half + length * 0.5f - start) / speed;
        }

        public static Advice Level2(VelocityLevelVariant v, float trainLength, float step, float maxSpeed)
        {
            var best = new Advice();
            float bestTime = float.PositiveInfinity;
            float top = Mathf.Min(maxSpeed, ComfortSpeed);
            for (float a = step; a <= top + 1e-3f; a += step)
                for (float b = step; b <= top + 1e-3f; b += step)
                {
                    CrossingWindow(v.startDistanceA, a, v.crossingDistanceA, v.crossingHalfWidth, trainLength, out float inA, out float outA);
                    CrossingWindow(v.startDistanceB, b, v.crossingDistanceB, v.crossingHalfWidth, trainLength, out float inB, out float outB);
                    if (inA <= 0f || inB <= 0f) continue;
                    float margin = Mathf.Max(inB - outA, inA - outB);
                    float done = Mathf.Max(outA, outB);
                    if (margin < CrossingMarginSeconds || done > v.timeLimitSeconds - 10f) continue;
                    if (done < bestTime - 1e-3f) { bestTime = done; best = new Advice { valid = true, speedA = a, speedB = b }; }
                }
            return best;
        }

        /// <summary>Seconds after START that a train leaving 'start' toward 'zoneEdge' at 'speed' can still stop in time
        /// with the emergency brake, minus a safety allowance.</summary>
        public static float LatestBrake(float frontStart, float zoneEdge, float speed, float emergencyBraking, float allowance)
        {
            float stopDistance = speed * speed / (2f * Mathf.Max(0.1f, emergencyBraking));
            return (Mathf.Abs(zoneEdge - frontStart) - stopDistance - allowance) / speed;
        }

        public static Advice Level3(VelocityLevelVariant v, float trainLength, float step, float emergencyBraking, float minimumRun)
        {
            float zoneStart = v.dangerCentre - v.dangerHalfWidth, zoneEnd = v.dangerCentre + v.dangerHalfWidth;
            float frontA = v.startDistanceA + trainLength * 0.5f, frontB = v.startDistanceB - trainLength * 0.5f;
            // the slowest comfortable pair that still leaves at least 4 s to press BRAKE
            for (float s = 2f * step; s >= step - 1e-3f; s -= step)
            {
                float from = minimumRun / s + 0.5f;
                float by = Mathf.Min(LatestBrake(frontA, zoneStart, s, emergencyBraking, 3f), LatestBrake(frontB, zoneEnd, s, emergencyBraking, 3f));
                if (by - from >= 4f && by < v.timeLimitSeconds - 10f) return new Advice { valid = true, speedA = s, speedB = s, brakeFrom = from, brakeBy = by };
            }
            return new Advice();
        }

        /// <summary>The "SET THESE VALUES" lines for the briefing popup, or empty when the level needs none.</summary>
        public static string Text(VelocityObjectiveType type, VelocityLevelVariant v, float trainLength, float step, float maxSpeed, float emergencyBraking, float minimumRun)
        {
            if (v == null) return string.Empty;
            // centred, so the block stands out in the middle of the popup
            const string Head = "<align=center><color=#5CFF7A><b>SET THESE VALUES</b></color>\n";
            if (type == VelocityObjectiveType.DirectionDelivery)
            {
                var a = Level2(v, trainLength, step, maxSpeed);
                if (!a.valid) return string.Empty;
                string first = a.speedA >= a.speedB ? "Train A" : "Train B";
                return Head + "Train A (east):  <b>" + a.speedA.ToString("0") + " m/s</b>        Train B (north):  <b>" + a.speedB.ToString("0") + " m/s</b>\n"
                    + "Then press START.  " + first + " reaches the crossing first; the other arrives after it has passed.</align>";
            }
            if (type == VelocityObjectiveType.HeadOnRescue)
            {
                var a = Level3(v, trainLength, step, emergencyBraking, minimumRun);
                if (!a.valid) return string.Empty;
                return Head + "Train A (east):  <b>" + a.speedA.ToString("0") + " m/s</b>        Train B (west):  <b>" + a.speedB.ToString("0") + " m/s</b>\n"
                    + "Press START, count about <b>" + Mathf.RoundToInt((a.brakeFrom + a.brakeBy) * 0.5f) + " seconds</b>, then press the red <b>BRAKE</b> button\n"
                    + "(any time between " + Mathf.CeilToInt(a.brakeFrom) + " s and " + Mathf.FloorToInt(a.brakeBy) + " s works).</align>";
            }
            return string.Empty;
        }
    }
}
