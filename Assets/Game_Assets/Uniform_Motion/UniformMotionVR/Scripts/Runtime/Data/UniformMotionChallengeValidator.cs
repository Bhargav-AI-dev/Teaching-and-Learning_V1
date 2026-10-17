using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Rejects variants with invalid time, off-rail positions, unachievable ball speeds or unclear answers.</summary>
    public static class UniformMotionChallengeValidator
    {
        public static bool Validate(UniformMotionChallengeVariant v, UniformMotionGameSettings s, UniformLaneGeometry lane, List<string> errors)
        {
            int before = errors.Count;
            if (v == null) { errors.Add("variant is missing"); return false; }
            string p = "[" + v.id + "] ";
            if (string.IsNullOrEmpty(v.id)) errors.Add(p + "has no stable id");
            if (v.IsLevel1) ValidateLevel1(v, s, p, errors);
            else ValidateRail(v, s, lane, p, errors);
            return errors.Count == before;
        }

        static void ValidateLevel1(UniformMotionChallengeVariant v, UniformMotionGameSettings s, string p, List<string> errors)
        {
            if (v.distance <= 0f || v.distance > s.maxLevel1Distance) errors.Add(p + "target distance " + v.distance + " m is outside 0.." + s.maxLevel1Distance + " m");
            if (v.ballSpeed < s.minBallSpeed || v.ballSpeed > s.maxBallSpeed) errors.Add(p + "ball speed " + v.ballSpeed + " m/s is outside the launcher range");
            if (!UniformMotionMath.TryTravelTime(v.distance, v.ballSpeed, out float t)) { errors.Add(p + "travel time t = d / v is undefined"); return; }
            if (v.timeOptions == null || v.timeOptions.Length < 2) { errors.Add(p + "needs at least two time choices"); return; }
            int matches = 0;
            for (int i = 0; i < v.timeOptions.Length; i++)
            {
                if (v.timeOptions[i] <= 0f) errors.Add(p + "time choice " + v.timeOptions[i] + " s is not positive");
                if (Mathf.Abs(v.timeOptions[i] - t) <= s.timeTolerance) matches++;
                for (int j = i + 1; j < v.timeOptions.Length; j++)
                    if (Mathf.Abs(v.timeOptions[i] - v.timeOptions[j]) <= s.timeTolerance * 2f) errors.Add(p + "time choices " + v.timeOptions[i] + " and " + v.timeOptions[j] + " are too close to tell apart");
            }
            if (matches != 1) errors.Add(p + "exactly one time choice must equal d / v = " + t + " s (found " + matches + ")");
        }

        static void ValidateRail(UniformMotionChallengeVariant v, UniformMotionGameSettings s, UniformLaneGeometry lane, string p, List<string> errors)
        {
            if (!UniformMotionMath.IsValidHorizon(v.horizon)) { errors.Add(p + "time horizon T = " + v.horizon + " s must be greater than zero"); return; }
            if (Mathf.Abs(v.velocity) < s.minTargetSpeed) errors.Add(p + "target velocity " + v.velocity + " m/s is too small to show motion");
            if (!lane.OnRail(v.x0)) errors.Add(p + "start x0 = " + v.x0 + " m is off the rail");
            float x = v.CorrectPosition;
            if (!lane.OnRail(x)) errors.Add(p + "future position x = " + x + " m is off the rail");
            if (Mathf.Abs(UniformMotionMath.SnapToStep(x, s.markerStep) - x) > 1e-3f) errors.Add(p + "future position " + x + " m cannot be marked with " + s.markerStep + " m steps");
            if (v.level == UniformMotionLevelId.Level2ConstantVelocity)
            {
                if (!UniformMotionMath.IsValidHorizon(v.observeSeconds) || v.observeSeconds >= v.horizon) errors.Add(p + "observation run must be shorter than T");
                else if (!lane.OnRail(v.x0 + v.velocity * v.observeSeconds)) errors.Add(p + "demonstration run leaves the rail");
            }
            float need = lane.BallSpeedTo(x, v.horizon);
            if (need < s.minBallSpeed || need > s.maxBallSpeed) errors.Add(p + "guided ball would need " + need.ToString("0.00") + " m/s, outside " + s.minBallSpeed + ".." + s.maxBallSpeed);
            float worst = Mathf.Max(lane.BallSpeedTo(0f, v.horizon), lane.BallSpeedTo(lane.RailLength, v.horizon));
            if (worst > s.maxBallSpeed) errors.Add(p + "a marker at the rail end would need " + worst.ToString("0.00") + " m/s");
        }
    }
}