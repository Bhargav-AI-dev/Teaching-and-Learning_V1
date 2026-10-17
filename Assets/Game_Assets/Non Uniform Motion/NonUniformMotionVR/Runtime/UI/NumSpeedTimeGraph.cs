using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Live speed-time graph drawn only from <see cref="NumMotionRecorder"/> samples: thick yellow trace (one bounded
    /// mesh), checkpoint dots at the checkpoint samples, a highlighted interval and evidence callouts placed on the
    /// intervals the analyzer actually found. Axis maxima are chosen once per attempt and then stay fixed.
    /// </summary>
    public sealed class NumSpeedTimeGraph : MonoBehaviour
    {
        public NumMotionRecorder recorder;
        [Tooltip("Plot area size in local units; local origin of the plot is the bottom-left corner at plotOrigin.")]
        public Vector2 plotSize = new Vector2(1.6f, 0.9f);
        public Vector2 plotOrigin = new Vector2(-0.8f, -0.45f);
        public MeshFilter trace;
        public float traceWidth = 0.022f;
        public Transform[] dots = new Transform[0];
        public Transform highlight;
        public TMP_Text[] timeTicks = new TMP_Text[0];
        public TMP_Text[] speedTicks = new TMP_Text[0];
        public Transform risingCallout;
        public TMP_Text risingText;
        public Transform fallingCallout;
        public TMP_Text fallingText;
        public int maxPoints = 600;
        public float localZ = -0.012f;

        readonly List<Vector2> points = new List<Vector2>();
        readonly List<NumMotionSample> source = new List<NumMotionSample>();
        readonly List<int> checkpointPointIndices = new List<int>();
        Mesh mesh;
        int dotCount;

        public float TimeMax { get; private set; } = 20f;
        public float SpeedMax { get; private set; } = 20f;
        public int PointCount => points.Count;
        public Vector2 PointAt(int i) { return points[i]; }
        public NumMotionSample SourceAt(int i) { return source[i]; }
        public int DotCount => dotCount;
        public Vector2 DotPosition(int i) { return (Vector2)dots[i].localPosition - plotOrigin; }

        void Awake() { EnsureMesh(); }

        void EnsureMesh()
        {
            if (mesh != null || trace == null) return;
            mesh = new Mesh { name = "NUM_GraphTrace" };
            mesh.MarkDynamic();
            trace.sharedMesh = mesh;
        }

        void OnEnable()
        {
            if (recorder == null) return;
            recorder.SampleRecorded += OnSample;
            recorder.CheckpointRecorded += OnCheckpoint;
            recorder.Cleared += Clear;
            Rebuild();
        }

        void OnDisable()
        {
            if (recorder == null) return;
            recorder.SampleRecorded -= OnSample;
            recorder.CheckpointRecorded -= OnCheckpoint;
            recorder.Cleared -= Clear;
        }

        /// <summary>Fixes the axis maxima for this attempt (from the variant's validated run, scaled for comfort mode).</summary>
        public void BeginAttempt(float expectedDuration, float expectedMaxSpeed)
        {
            TimeMax = NumGraphMeshBuilder.NiceMax(expectedDuration * 1.05f + 0.5f, 5f, 10f);
            SpeedMax = NumGraphMeshBuilder.NiceMax(expectedMaxSpeed + 1f, 5f, 10f);
            for (int i = 0; i < timeTicks.Length; i++) if (timeTicks[i] != null) timeTicks[i].text = (TimeMax * i / Mathf.Max(1, timeTicks.Length - 1)).ToString("0");
            for (int i = 0; i < speedTicks.Length; i++) if (speedTicks[i] != null) speedTicks[i].text = (SpeedMax * i / Mathf.Max(1, speedTicks.Length - 1)).ToString("0");
            Clear();
            Rebuild();
        }

        public void Clear()
        {
            points.Clear();
            source.Clear();
            checkpointPointIndices.Clear();
            dotCount = 0;
            foreach (var d in dots) if (d != null) d.gameObject.SetActive(false);
            ClearHighlight();
            HideCallouts();
            EnsureMesh();
            if (mesh != null) mesh.Clear();
        }

        void OnSample(NumMotionSample s)
        {
            points.Add(NumGraphMeshBuilder.Map(s.time, s.speed, plotSize, TimeMax, SpeedMax));
            source.Add(s);
            Rebuild();
        }

        void OnCheckpoint(NumCheckpointResult c)
        {
            if (dotCount >= dots.Length || dots[dotCount] == null) return;
            var p = NumGraphMeshBuilder.Map(c.Time, c.Speed, plotSize, TimeMax, SpeedMax) + plotOrigin;
            dots[dotCount].localPosition = new Vector3(p.x, p.y, localZ * 1.5f);
            dots[dotCount].gameObject.SetActive(true);
            dotCount++;
            checkpointPointIndices.Add(points.Count - 1);
        }

        /// <summary>Redraws everything from the recorder (used after enabling or rescaling).</summary>
        public void Rebuild()
        {
            EnsureMesh();
            if (mesh == null) return;
            if (recorder != null && points.Count == 0 && recorder.HasSamples)
            {
                foreach (var s in recorder.Samples) { points.Add(NumGraphMeshBuilder.Map(s.time, s.speed, plotSize, TimeMax, SpeedMax)); source.Add(s); }
                foreach (var c in recorder.Checkpoints) OnCheckpoint(c);
            }
            var idx = NumGraphMeshBuilder.Downsample(points, maxPoints, checkpointPointIndices);
            NumGraphMeshBuilder.BuildRibbon(mesh, points, idx, traceWidth, plotOrigin);
            trace.transform.localPosition = new Vector3(0f, 0f, localZ);
        }

        public void Highlight(float t0, float t1)
        {
            if (highlight == null) return;
            if (!(t1 > t0)) { ClearHighlight(); return; }
            float x0 = Mathf.Clamp01(t0 / TimeMax) * plotSize.x, x1 = Mathf.Clamp01(t1 / TimeMax) * plotSize.x;
            highlight.localPosition = new Vector3(plotOrigin.x + (x0 + x1) * 0.5f, plotOrigin.y + plotSize.y * 0.5f, localZ * 0.5f);
            highlight.localScale = new Vector3(Mathf.Max(0.005f, x1 - x0), plotSize.y, 1f);
            highlight.gameObject.SetActive(true);
        }

        public void ClearHighlight() { if (highlight != null) highlight.gameObject.SetActive(false); }

        void HideCallouts()
        {
            if (risingCallout != null) risingCallout.gameObject.SetActive(false);
            if (fallingCallout != null) fallingCallout.gameObject.SetActive(false);
        }

        /// <summary>Places the two callouts on the longest rising and longest falling intervals actually recorded.</summary>
        public void ShowEvidenceCallouts(IList<NumMotionInterval> intervals, System.Func<string, string> sectionWord)
        {
            HideCallouts();
            NumMotionInterval? up = null, down = null;
            foreach (var iv in intervals)
            {
                float dv = iv.endSpeed - iv.startSpeed;
                if (iv.trend == NumSpeedTrend.Increasing && (up == null || dv > up.Value.endSpeed - up.Value.startSpeed)) up = iv;
                if (iv.trend == NumSpeedTrend.Decreasing && (down == null || dv < down.Value.endSpeed - down.Value.startSpeed)) down = iv;
            }
            Place(risingCallout, risingText, up, "Speed increases", sectionWord);
            Place(fallingCallout, fallingText, down, "Speed decreases", sectionWord);
            if (risingCallout != null && fallingCallout != null && risingCallout.gameObject.activeSelf && fallingCallout.gameObject.activeSelf &&
                Mathf.Abs(risingCallout.localPosition.x - fallingCallout.localPosition.x) < plotSize.x * 0.35f)
            {
                // keep both readable: move the falling callout to the lower half of the plot
                var p = fallingCallout.localPosition;
                fallingCallout.localPosition = new Vector3(Mathf.Clamp(p.x + plotSize.x * 0.3f, plotOrigin.x + plotSize.x * 0.15f, plotOrigin.x + plotSize.x * 0.85f), plotOrigin.y + plotSize.y * 0.22f, p.z);
            }
        }

        void Place(Transform callout, TMP_Text text, NumMotionInterval? iv, string head, System.Func<string, string> sectionWord)
        {
            if (callout == null || iv == null) return;
            var v = iv.Value;
            float tm = (v.startTime + v.endTime) * 0.5f;
            float vm = Mathf.Max(v.startSpeed, v.endSpeed);
            var p = NumGraphMeshBuilder.Map(tm, vm, plotSize, TimeMax, SpeedMax) + plotOrigin;
            float y = Mathf.Min(p.y + plotSize.y * 0.16f, plotOrigin.y + plotSize.y * 0.95f);
            callout.localPosition = new Vector3(Mathf.Clamp(p.x, plotOrigin.x + plotSize.x * 0.15f, plotOrigin.x + plotSize.x * 0.85f), y, localZ * 2f);
            // name the section where the change ends (e.g. the bottom of the drop), from the recorded samples
            string sec = recorder != null && recorder.HasSamples ? recorder.SampleAtTime(v.endTime - 0.05f).sectionId : v.sectionId;
            string where = sectionWord != null ? sectionWord(sec) : "";
            if (text != null) text.text = string.IsNullOrEmpty(where) ? head : head + "\n(" + where + ")";
            callout.gameObject.SetActive(true);
        }
    }
}