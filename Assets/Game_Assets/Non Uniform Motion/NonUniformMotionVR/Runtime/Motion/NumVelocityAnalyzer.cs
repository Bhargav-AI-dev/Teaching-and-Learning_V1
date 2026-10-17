using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Separately reports speed increasing / decreasing / approximately constant, direction changing and velocity
    /// changing, using tolerances and a minimum interval so noise cannot flicker a classification.
    /// </summary>
    public static class NumVelocityAnalyzer
    {
        public static NumSpeedTrend Trend(float vStart, float vEnd, float tolerance)
        {
            float dv = vEnd - vStart;
            if (dv > tolerance) return NumSpeedTrend.Increasing;
            if (dv < -tolerance) return NumSpeedTrend.Decreasing;
            return NumSpeedTrend.Constant;
        }

        /// <summary>Rate of change of the velocity direction between two samples, degrees per second.</summary>
        public static float TurnRate(NumMotionSample a, NumMotionSample b)
        {
            float dt = b.time - a.time;
            if (dt <= 1e-4f) return 0f;
            return Vector3.Angle(a.tangent, b.tangent) / dt;
        }

        /// <summary>Rate of change of the horizontal heading, degrees per second (a flat turn).</summary>
        public static float HeadingRate(NumMotionSample a, NumMotionSample b)
        {
            float dt = b.time - a.time;
            if (dt <= 1e-4f) return 0f;
            return Mathf.Abs(Mathf.DeltaAngle(a.HeadingDegrees, b.HeadingDegrees)) / dt;
        }

        static int IndexAtTime(IList<NumMotionSample> s, float t)
        {
            int best = 0;
            for (int i = 0; i < s.Count; i++) if (s[i].time <= t + 1e-4f) best = i; else break;
            return best;
        }

        /// <summary>Classifies the interval [t0, t1] of a recording.</summary>
        public static NumMotionInterval Classify(IList<NumMotionSample> samples, float t0, float t1, float speedTolerance, float directionRateTolerance)
        {
            var r = new NumMotionInterval { startTime = t0, endTime = t1 };
            if (samples == null || samples.Count < 2) return r;
            int i0 = IndexAtTime(samples, t0), i1 = IndexAtTime(samples, t1);
            if (i1 <= i0) i1 = Mathf.Min(samples.Count - 1, i0 + 1);
            r.startSpeed = samples[i0].speed;
            r.endSpeed = samples[i1].speed;
            r.trend = Trend(r.startSpeed, r.endSpeed, speedTolerance);
            float angle = 0f;
            for (int i = i0 + 1; i <= i1; i++) angle += Vector3.Angle(samples[i - 1].tangent, samples[i].tangent);
            float dt = samples[i1].time - samples[i0].time;
            r.directionChanging = dt > 0f && angle / dt > directionRateTolerance;
            r.sectionId = samples[(i0 + i1) / 2].sectionId;
            return r;
        }

        /// <summary>Splits a recording into intervals of constant classification (minimum length enforced).</summary>
        public static List<NumMotionInterval> Segment(IList<NumMotionSample> samples, float accelerationTolerance, float directionRateTolerance, float minimumInterval)
        {
            var result = new List<NumMotionInterval>();
            if (samples == null || samples.Count < 3) return result;
            int n = samples.Count;
            var trend = new NumSpeedTrend[n];
            var turning = new bool[n];
            for (int i = 0; i < n; i++)
            {
                int a = Mathf.Max(0, i - 3), b = Mathf.Min(n - 1, i + 3);
                float dt = samples[b].time - samples[a].time;
                float slope = dt > 0f ? (samples[b].speed - samples[a].speed) / dt : 0f;
                trend[i] = slope > accelerationTolerance ? NumSpeedTrend.Increasing : slope < -accelerationTolerance ? NumSpeedTrend.Decreasing : NumSpeedTrend.Constant;
                turning[i] = TurnRate(samples[a], samples[b]) > directionRateTolerance;
            }
            int start = 0;
            for (int i = 1; i <= n; i++)
            {
                if (i == n || trend[i] != trend[start] || turning[i] != turning[start])
                {
                    var iv = new NumMotionInterval
                    {
                        startTime = samples[start].time,
                        endTime = samples[i - 1].time,
                        startSpeed = samples[start].speed,
                        endSpeed = samples[i - 1].speed,
                        trend = trend[start],
                        directionChanging = turning[start],
                        sectionId = samples[(start + i - 1) / 2].sectionId
                    };
                    if (result.Count > 0 && iv.Duration < minimumInterval)
                    {
                        var last = result[result.Count - 1];
                        last.endTime = iv.endTime;
                        last.endSpeed = iv.endSpeed;
                        result[result.Count - 1] = last;
                    }
                    else result.Add(iv);
                    start = i;
                }
            }
            // merge neighbours that ended up identical after absorbing short pieces
            for (int i = result.Count - 1; i > 0; i--)
            {
                if (result[i].trend == result[i - 1].trend && result[i].directionChanging == result[i - 1].directionChanging)
                {
                    var a = result[i - 1];
                    a.endTime = result[i].endTime;
                    a.endSpeed = result[i].endSpeed;
                    result[i - 1] = a;
                    result.RemoveAt(i);
                }
            }
            return result;
        }

        public static int IndexOfMinSpeed(IList<NumCheckpointResult> cps)
        {
            int best = -1;
            for (int i = 0; i < cps.Count; i++) if (cps[i].captured && (best < 0 || cps[i].Speed < cps[best].Speed)) best = i;
            return best;
        }

        public static int IndexOfMaxSpeed(IList<NumCheckpointResult> cps)
        {
            int best = -1;
            for (int i = 0; i < cps.Count; i++) if (cps[i].captured && (best < 0 || cps[i].Speed > cps[best].Speed)) best = i;
            return best;
        }
    }
}