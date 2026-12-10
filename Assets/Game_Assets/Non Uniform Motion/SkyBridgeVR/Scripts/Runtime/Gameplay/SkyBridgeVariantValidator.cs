using System;
using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Rejects a variant whose data cannot be played as written: wrong totals or counts, non-positive or non-finite
    /// values, a speed above the limit, all-equal (uniform) spans, bad existing indices or duplicate ids. Values are
    /// never normalised: an invalid row is refused and the reason reported.
    /// </summary>
    public static class SkyBridgeVariantValidator
    {
        const double Eps = 1e-4;

        public static List<string> Validate(SkyBridgeVariantDefinition v, SkyBridgeLevelDefinition level, double maxSpeed = 3.0)
        {
            var errors = new List<string>();
            if (v == null) { errors.Add("variant missing"); return errors; }
            string id = string.IsNullOrEmpty(v.variantId) ? "(no id)" : v.variantId;
            if (string.IsNullOrEmpty(v.variantId)) errors.Add(id + ": empty id");
            if (level != null && v.levelNumber != level.levelNumber) errors.Add(id + ": belongs to level " + v.levelNumber + ", not " + level.levelNumber);
            double dt = v.spanDuration;
            if (double.IsNaN(dt) || double.IsInfinity(dt) || dt <= 0) errors.Add(id + ": span duration must be positive and finite");
            if (v.distances == null || v.distances.Length == 0) { errors.Add(id + ": no spans"); return errors; }
            for (int i = 0; i < v.distances.Length; i++)
            {
                double d = v.distances[i];
                if (double.IsNaN(d) || double.IsInfinity(d) || d <= 0) errors.Add(id + ": span " + (i + 1) + " length must be positive and finite");
                else if (dt > 0 && d / dt > maxSpeed + Eps) errors.Add(id + ": span " + (i + 1) + " speed " + SkyBridgeMath.Format(d / dt) + " m/s exceeds " + SkyBridgeMath.Format(maxSpeed) + " m/s");
            }
            bool unequal = false;
            for (int i = 1; i < v.distances.Length; i++) if (Math.Abs(v.distances[i] - v.distances[0]) > Eps) unequal = true;
            if (!unequal) errors.Add(id + ": all spans are equal, so the motion would be uniform");

            var seen = new HashSet<int>();
            if (v.existingSpans != null)
                foreach (int e in v.existingSpans)
                {
                    if (e < 1 || e > v.distances.Length) errors.Add(id + ": existing span index " + e + " out of range");
                    if (!seen.Add(e)) errors.Add(id + ": existing span index " + e + " repeated");
                }

            if (level != null)
            {
                if (v.distances.Length != level.SpanCount) errors.Add(id + ": " + v.distances.Length + " spans, level needs " + level.SpanCount);
                if (Math.Abs(v.TotalDistance - level.targetDistance) > Eps) errors.Add(id + ": total distance " + SkyBridgeMath.Format(v.TotalDistance) + " m, level needs " + SkyBridgeMath.Format(level.targetDistance) + " m");
                if (Math.Abs(v.TotalTime - level.targetTime) > Eps) errors.Add(id + ": total time " + SkyBridgeMath.Format(v.TotalTime) + " s, level needs " + SkyBridgeMath.Format(level.targetTime) + " s");
                if (v.MissingCount != level.fixCount) errors.Add(id + ": " + v.MissingCount + " missing links, level needs " + level.fixCount);
                int existing = v.SpanCount - v.MissingCount;
                if (existing != level.existingCount) errors.Add(id + ": " + existing + " existing spans, level needs " + level.existingCount);
            }
            return errors;
        }

        /// <summary>Every variant of a level plus duplicate ids and duplicate distance patterns.</summary>
        public static List<string> ValidateLevel(SkyBridgeLevelDefinition level, double maxSpeed = 3.0)
        {
            var errors = new List<string>();
            if (level == null) { errors.Add("level missing"); return errors; }
            if (level.variants == null || level.variants.Length < 2) errors.Add("level " + level.levelNumber + ": needs at least two variants for retries");
            var ids = new HashSet<string>();
            var patterns = new HashSet<string>();
            if (level.variants != null)
                foreach (var v in level.variants)
                {
                    errors.AddRange(Validate(v, level, maxSpeed));
                    if (v == null) continue;
                    if (!ids.Add(v.variantId)) errors.Add("level " + level.levelNumber + ": duplicate variant id " + v.variantId);
                    string p = Pattern(v);
                    if (!patterns.Add(p)) errors.Add("level " + level.levelNumber + ": variant " + v.variantId + " repeats another variant's layout");
                }
            return errors;
        }

        static string Pattern(SkyBridgeVariantDefinition v)
        {
            var parts = new List<string>();
            if (v.distances != null) foreach (var d in v.distances) parts.Add(SkyBridgeMath.Format(d));
            var ex = v.existingSpans != null ? (int[])v.existingSpans.Clone() : new int[0];
            Array.Sort(ex);
            return string.Join(",", parts) + "|" + string.Join(",", ex);
        }
    }
}
