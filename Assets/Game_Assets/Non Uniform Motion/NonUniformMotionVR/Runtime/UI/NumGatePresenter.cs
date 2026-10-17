using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Sub-level A: gates every X m along the measured window, each labelled with the time taken since the previous
    /// gate once the cart passes. Sub-level B: a marker dropped every T s at the cart, labelled with the distance
    /// covered since the previous marker. All labels come from recorded samples.
    /// </summary>
    public sealed class NumGatePresenter : MonoBehaviour
    {
        public NumMotionRecorder recorder;
        public Transform[] gates = new Transform[0];
        public TMP_Text[] labels = new TMP_Text[0];
        public Transform viewer;
        public float referenceDistance = 18f;

        NumTrackPath path;
        NumMeasureMode mode;
        float spacing, windowStart, windowEnd;
        int used;
        readonly List<float> markTimes = new List<float>();
        readonly List<float> markDistances = new List<float>();
        float nextMarkTime = float.NaN;
        readonly Dictionary<string, int> gateIndex = new Dictionary<string, int>();
        readonly List<float> gateTimes = new List<float>();

        public int ActiveCount => used;
        public string LabelText(int i) { return i < used && labels[i] != null ? labels[i].text : ""; }

        void OnEnable()
        {
            if (recorder == null) return;
            recorder.CheckpointRecorded += OnCheckpoint;
            recorder.SampleRecorded += OnSample;
        }

        void OnDisable()
        {
            if (recorder == null) return;
            recorder.CheckpointRecorded -= OnCheckpoint;
            recorder.SampleRecorded -= OnSample;
        }

        public void Clear()
        {
            foreach (var g in gates) if (g != null) g.gameObject.SetActive(false);
            used = 0;
            markTimes.Clear(); markDistances.Clear(); gateIndex.Clear(); gateTimes.Clear();
            nextMarkTime = float.NaN;
        }

        void Put(int i, float distance, string text)
        {
            var f = path.Evaluate(distance);
            var g = gates[i];
            g.SetPositionAndRotation(f.position, Quaternion.LookRotation(f.tangent, f.up));
            g.gameObject.SetActive(true);
            if (labels[i] != null) labels[i].text = text;
        }

        /// <summary>Sub-level A: builds a gate at every distance (labels show the distance until crossed).</summary>
        public void ConfigureDistance(NumTrackPath p, IList<float> gateDistances, float gap)
        {
            Clear();
            path = p; mode = NumMeasureMode.Distance; spacing = gap;
            for (int i = 0; i < gateDistances.Count && i < gates.Length; i++)
            {
                Put(i, gateDistances[i], i == 0 ? "START" : $"{gap * i:0} m");
                gateIndex[NumGapAnalysis.GatePrefix + i] = i;
                gateTimes.Add(float.NaN);
                used = i + 1;
            }
        }

        /// <summary>Sub-level B: markers appear during the ride every <paramref name="interval"/> s inside the window.</summary>
        public void ConfigureTime(NumTrackPath p, float interval, float start, float end)
        {
            Clear();
            path = p; mode = NumMeasureMode.Time; spacing = interval; windowStart = start; windowEnd = end;
        }

        void OnCheckpoint(NumCheckpointResult c)
        {
            if (mode != NumMeasureMode.Distance || !gateIndex.TryGetValue(c.checkpointId, out int i)) return;
            gateTimes[i] = c.Time;
            if (i == 0) { if (labels[i] != null) labels[i].text = "START\n0.00 s"; return; }
            float prev = gateTimes[i - 1];
            if (!float.IsNaN(prev) && labels[i] != null) labels[i].text = $"\u0394t {c.Time - prev:0.00} s";
        }

        void OnSample(NumMotionSample s)
        {
            if (mode != NumMeasureMode.Time || path == null) return;
            if (s.distance < windowStart - 1e-3f || s.distance > windowEnd + 1e-3f) return;
            bool first = float.IsNaN(nextMarkTime);
            if (!first && s.time < nextMarkTime - 1e-4f) return;
            if (used >= gates.Length) return;
            nextMarkTime = first ? s.time + spacing : nextMarkTime + spacing;
            string text = first ? "START" : $"\u0394d {s.distance - markDistances[markDistances.Count - 1]:0.0} m";
            markTimes.Add(s.time); markDistances.Add(s.distance);
            Put(used, s.distance, text);
            used++;
        }

        void LateUpdate()
        {
            var v = viewer != null ? viewer : (Camera.main != null ? Camera.main.transform : null);
            if (v == null) return;
            for (int i = 0; i < used; i++)
            {
                var l = labels[i];
                if (l == null) continue;
                var t = l.transform.parent;
                Vector3 d = t.position - v.position; d.y = 0f;
                if (d.sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                t.localScale = Vector3.one * Mathf.Clamp(Vector3.Distance(v.position, t.position) / referenceDistance, 0.5f, 3f);
            }
        }
    }
}