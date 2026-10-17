using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Builds equal-distance gates / equal-time markers and turns the recorded samples into gap rows.</summary>
    public static class NumGapAnalysis
    {
        public const string GatePrefix = "gate_";
        public static readonly float[] DistanceChoices = { 5f, 10f, 20f };
        public static readonly float[] TimeChoices = { 1f, 2f, 3f };

        /// <summary>Gate distances every <paramref name="spacing"/> metres inside the measured window (first gate at its start).</summary>
        public static List<float> GateDistances(float start, float end, float spacing)
        {
            var l = new List<float>();
            if (spacing <= 0f) return l;
            for (float d = start; d <= end + 1e-3f; d += spacing) l.Add(d);
            return l;
        }

        /// <summary>Runtime copy of the variant with the gates added as checkpoints (ids gate_0, gate_1, ...).</summary>
        public static NumLevelVariant WithGates(NumLevelVariant source, IList<float> gates)
        {
            var v = Object.Instantiate(source);
            v.name = source.name + " (gates)";
            for (int i = 0; i < gates.Count; i++)
                v.checkpoints.Add(new NumCheckpointDefinition { id = GatePrefix + i, title = "Gate " + (i + 1), distance = gates[i], color = Color.white });
            v.checkpoints.Sort((a, b) => a.distance.CompareTo(b.distance));
            return v;
        }

        public static bool IsGate(string id) { return id != null && id.StartsWith(GatePrefix); }

        /// <summary>Equal-distance rows from the recorded gate checkpoint samples (interpolated crossing times).</summary>
        public static List<NumGapRow> DistanceRows(IList<NumCheckpointResult> checkpoints)
        {
            var gates = new List<NumCheckpointResult>();
            foreach (var c in checkpoints) if (IsGate(c.checkpointId) && c.captured) gates.Add(c);
            gates.Sort((a, b) => a.sample.distance.CompareTo(b.sample.distance));
            var rows = new List<NumGapRow>();
            for (int i = 1; i < gates.Count; i++)
            {
                var a = gates[i - 1].sample; var b = gates[i].sample;
                rows.Add(new NumGapRow { index = i, startDistance = a.distance, endDistance = b.distance, startTime = a.time, endTime = b.time, startSpeed = a.speed, endSpeed = b.speed, sectionId = b.sectionId });
            }
            return rows;
        }

        /// <summary>Equal-time rows: samples every <paramref name="interval"/> seconds while the cart is inside the window.</summary>
        public static List<NumGapRow> TimeRows(IList<NumMotionSample> samples, float interval, float windowStart, float windowEnd)
        {
            var marks = TimeMarks(samples, interval, windowStart, windowEnd);
            var rows = new List<NumGapRow>();
            for (int i = 1; i < marks.Count; i++)
            {
                var a = marks[i - 1]; var b = marks[i];
                rows.Add(new NumGapRow { index = i, startDistance = a.distance, endDistance = b.distance, startTime = a.time, endTime = b.time, startSpeed = a.speed, endSpeed = b.speed, sectionId = b.sectionId });
            }
            return rows;
        }

        /// <summary>The samples that become time markers: the first sample inside the window, then every interval after it.</summary>
        public static List<NumMotionSample> TimeMarks(IList<NumMotionSample> samples, float interval, float windowStart, float windowEnd)
        {
            var marks = new List<NumMotionSample>();
            float next = float.NaN;
            foreach (var s in samples)
            {
                if (s.distance < windowStart - 1e-3f || s.distance > windowEnd + 1e-3f) continue;
                if (float.IsNaN(next)) { marks.Add(s); next = s.time + interval; continue; }
                if (s.time >= next - 1e-4f) { marks.Add(s); next += interval; }
            }
            return marks;
        }

        public static string RowsText(NumSubLevelResult r, System.Func<string, string> sectionName, int maxRows = 12)
        {
            var sb = new StringBuilder();
            int n = r.rows.Count;
            int shown = Mathf.Min(n, maxRows);
            for (int i = 0; i < shown; i++)
            {
                var row = r.rows[i];
                string where = sectionName != null ? sectionName(row.sectionId) : row.sectionId;
                if (r.mode == NumMeasureMode.Distance)
                    sb.Append($"Gap {row.index}: <b>{row.DeltaDistance:0} m</b> in <b>{row.DeltaTime:0.00} s</b>  <size=80%>({where})</size>\n");
                else
                    sb.Append($"Gap {row.index}: <b>{row.DeltaTime:0} s</b> covered <b>{row.DeltaDistance:0.0} m</b>  <size=80%>({where})</size>\n");
            }
            if (n > shown) sb.Append($"<size=80%>... {n - shown} more gaps</size>\n");
            return sb.ToString().TrimEnd();
        }

        public static string SummaryText(NumSubLevelResult r, System.Func<string, string> sectionName)
        {
            if (r.rows.Count == 0) return "No gaps were measured.";
            if (r.mode == NumMeasureMode.Distance)
            {
                int lo = r.MinIndex(x => x.DeltaTime), hi = r.MaxIndex(x => x.DeltaTime);
                return $"Every gap was <b>{r.spacing:0} m</b>.\nQuickest: <b>{r.rows[lo].DeltaTime:0.00} s</b> ({sectionName(r.rows[lo].sectionId)})\nSlowest: <b>{r.rows[hi].DeltaTime:0.00} s</b> ({sectionName(r.rows[hi].sectionId)})\n\n<color=#FFC928>Equal distances, unequal times \u2192 NON-UNIFORM motion.</color>";
            }
            int s = r.MinIndex(x => x.DeltaDistance), l = r.MaxIndex(x => x.DeltaDistance);
            return $"Every gap was <b>{r.spacing:0} s</b>.\nShortest: <b>{r.rows[s].DeltaDistance:0.0} m</b> ({sectionName(r.rows[s].sectionId)})\nLongest: <b>{r.rows[l].DeltaDistance:0.0} m</b> ({sectionName(r.rows[l].sectionId)})\n\n<color=#FFC928>Equal times, unequal distances \u2192 NON-UNIFORM motion.</color>";
        }
    }
}