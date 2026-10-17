using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Acceptance rules for a simulated variant: no stall, reaches its stop, required trends with a clear
    /// margin, the level's target duration and shape, comfort-limited acceleration.</summary>
    public static class NumVariantRules
    {
        public const float Margin = 0.5f;

        public static List<string> Check(NumTrackPath path, NumPhysicsSettings ph, NumLevelVariant v, NumRideRun run)
        {
            var p = new List<string>();
            string s = v.ValidateStatic();
            if (s != null) p.Add(s);
            if (run.stalled) p.Add("stalled in an assessed section");
            if (!run.finished) p.Add("did not reach the end of its segment");
            if (run.finalSample.distance > v.endDistance + 0.05f) p.Add("crossed the segment end");
            if (run.maxAcceleration > ph.maxComfortAcceleration) p.Add($"acceleration {run.maxAcceleration:0.0} m/s2 exceeds comfort limit");
            if (!(v.measureEndDistance > v.measureStartDistance + 20f)) p.Add("measured window too short");
            var sp = v.measuredCheckpointSpeeds;
            if (sp == null || sp.Length != v.checkpoints.Count) { p.Add("checkpoint count mismatch"); return p; }
            foreach (var x in sp) if (x < 0f) { p.Add("a checkpoint was not crossed"); return p; }
            float T = run.finalSample.time;
            switch (v.level)
            {
                case 1:
                    if (T < 12f || T > 18f) p.Add($"Level 1 lasts {T:0.0} s (target about 15 s)");
                    if (!(sp[0] > sp[1] + Margin)) p.Add("the rise does not slow the cart");
                    if (!(sp[2] > sp[1] + Margin)) p.Add("the drop does not speed the cart up");
                    if (!(sp[3] < sp[2] - Margin)) p.Add("the final climb does not slow the cart");
                    float drop = TimeBetween(run, v.checkpoints[1].distance, v.checkpoints[2].distance);
                    if (drop < 4f || drop > 6.5f) p.Add($"the high-speed drop lasts {drop:0.0} s (target about 5 s)");
                    break;
                case 2:
                    if (T < 15f || T > 24f) p.Add($"Level 2 lasts {T:0.0} s (target about 20 s)");
                    if (!(sp[0] > sp[1] + Margin)) p.Add("climb does not slow toward the crest");
                    if (!(sp[2] > sp[1] + Margin)) p.Add("drop does not speed up");
                    int min = 0, max = 0;
                    for (int i = 1; i < sp.Length; i++) { if (sp[i] < sp[min]) min = i; if (sp[i] > sp[max]) max = i; }
                    if (min != 1) p.Add("the crest is not the slowest checkpoint");
                    if (max != 2) p.Add("the drop is not the fastest checkpoint");
                    float c0 = SpeedInSection(run, "curve", true), c1 = SpeedInSection(run, "curve", false);
                    if (Mathf.Abs(c1 - c0) > 0.8f) p.Add($"curve speed not near-constant ({c0:0.0} -> {c1:0.0})");
                    if (HeadingChange(run, "curve") < 60f) p.Add("curve turns too little");
                    break;
                case 3:
                    if (T < 16f || T > 26f) p.Add($"Level 3 lasts {T:0.0} s (target about 21 s)");
                    int lo = 0, hi = 0;
                    for (int i = 1; i < sp.Length; i++) { if (sp[i] < sp[lo]) lo = i; if (sp[i] > sp[hi]) hi = i; }
                    if (lo != 1) p.Add("the very top is not the slowest checkpoint");
                    if (hi != 2) p.Add("the very bottom is not the fastest checkpoint");
                    float topY = path.Evaluate(v.checkpoints[1].distance).position.y;
                    if (topY < 40f) p.Add($"top only {topY:0.0} m high");
                    float s0 = SpeedInSection(run, "steady", true), s1 = SpeedInSection(run, "steady", false);
                    if (s0 < 0f || Mathf.Abs(s1 - s0) > 1.2f) p.Add($"steady run not steady ({s0:0.0} -> {s1:0.0})");
                    if (TimeInSection(run, "steady") < 3.5f) p.Add("steady run too short");
                    break;
            }
            return p;
        }

        public static float TimeBetween(NumRideRun run, float d0, float d1)
        {
            float t0 = -1f, t1 = -1f;
            foreach (var s in run.samples) { if (t0 < 0f && s.distance >= d0) t0 = s.time; if (t1 < 0f && s.distance >= d1) t1 = s.time; }
            return t0 >= 0f && t1 >= 0f ? t1 - t0 : 0f;
        }

        public static float TimeInSection(NumRideRun run, string id)
        {
            float a = -1f, b = -1f;
            foreach (var s in run.samples) if (s.sectionId == id) { if (a < 0f) a = s.time; b = s.time; }
            return a < 0f ? 0f : b - a;
        }

        public static float SpeedInSection(NumRideRun run, string id, bool first)
        {
            float v = -1f;
            foreach (var s in run.samples) if (s.sectionId == id) { v = s.speed; if (first) break; }
            return v;
        }

        public static float HeadingChange(NumRideRun run, string id)
        {
            float total = 0f; NumMotionSample? prev = null;
            foreach (var s in run.samples)
            {
                if (s.sectionId != id) continue;
                if (prev.HasValue) total += Mathf.Abs(Mathf.DeltaAngle(prev.Value.HeadingDegrees, s.HeadingDegrees));
                prev = s;
            }
            return total;
        }
    }
}