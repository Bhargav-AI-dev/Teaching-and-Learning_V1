using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Feeds one <see cref="ArSpeedTimeGraphGraphic"/> from the telemetry recorder. Axes and the target line / corridor are derived
    /// from the mission variant before launch, so the scale stays fixed during an attempt. The plotted points are the telemetry
    /// samples themselves (time, speed) - nothing is differentiated or re-animated.
    /// </summary>
    public sealed class ArSpeedTimeGraphPresenter : MonoBehaviour
    {
        public ArSpeedTimeGraphGraphic graph;
        public ArTelemetryRecorder recorder;
        public TMP_Text[] yLabels = new TMP_Text[0];
        public TMP_Text[] xLabels = new TMP_Text[0];
        public TMP_Text titleText;
        public TMP_Text xAxisTitle;
        public TMP_Text yAxisTitle;
        public TMP_Text targetLabel;
        public TMP_Text phaseLabelA;
        public TMP_Text phaseLabelB;
        /// <summary>Show the whole recorded run (result panels) instead of following it live.</summary>
        public bool followLive = true;

        public enum Channel { Speed, Altitude }

        /// <summary>What the vertical axis shows: speed (m/s) or altitude (m).</summary>
        public Channel channel = Channel.Speed;

        int shownVersion = -1;
        ArRocketMissionVariant variant;
        ArRocketMissionDefinition definition;

        public ArRocketMissionVariant Variant { get { return variant; } }

        /// <summary>Plot points currently drawn (time, speed), exposed for the graph-to-telemetry consistency test.</summary>
        public IReadOnlyList<Vector2> PlotPoints { get { return graph.Points; } }

        public void SetVisible(bool on) { if (graph != null) graph.transform.parent.gameObject.SetActive(on); }

        /// <summary>Configures axes, target line, corridor, phase boundaries and labels for the variant and clears the run.</summary>
        public void Configure(ArRocketMissionDefinition def, ArRocketMissionVariant v, bool showGhost)
        {
            definition = def;
            variant = v;
            if (graph == null) return;
            graph.maxSpeed = (float)v.graphMaxSpeed;
            graph.maxTime = (float)v.graphMaxTime;
            graph.tickSpeed = (float)v.graphMaxAxisStep;
            graph.tickTime = graph.maxTime > 9f ? 2f : 1f;
            channel = Channel.Speed;
            if (yAxisTitle != null) yAxisTitle.text = "Speed\n(m/s)";
            graph.Points.Clear(); graph.PointSegments.Clear();
            graph.TargetLine.Clear(); graph.Regions.Clear(); graph.Boundaries.Clear(); graph.GhostCorridor.Clear();
            graph.HighlightFrom = graph.HighlightTo = 0f;
            graph.ShowGhost = showGhost;
            graph.ShowTargetLine = true;
            float T = (float)v.durationSeconds;
            var green = new Color(0.25f, 0.95f, 0.5f, 0.22f);
            switch (v.kind)
            {
                case ArMissionKind.Acceleration:
                    graph.TargetLine.Add(new Vector2(0f, (float)v.startSpeed)); graph.TargetLine.Add(new Vector2(T, (float)v.targetSpeed));
                    graph.Regions.Add(new ArSpeedTimeGraphGraphic.Region { T0 = T - 0.3f, T1 = T, V0 = (float)(v.targetSpeed - v.speedTolerance), V1 = (float)(v.targetSpeed + v.speedTolerance), Color = green });
                    graph.Regions.Add(new ArSpeedTimeGraphGraphic.Region { T0 = 0f, T1 = T, V0 = (float)v.overspeedThreshold, V1 = (float)v.overspeedThreshold + 0.4f * graph.tickSpeed * 0.25f, Color = new Color(1f, 0.25f, 0.2f, 0.45f) });
                    graph.GhostCorridor.Add(new Vector2(0f, 0f)); graph.GhostCorridor.Add(new Vector2(T, (float)v.targetSpeed));
                    break;
                case ArMissionKind.Cruise:
                    graph.TargetLine.Add(new Vector2(0f, (float)v.startSpeed)); graph.TargetLine.Add(new Vector2(T, (float)v.targetSpeed));
                    graph.TargetLine.Add(new Vector2(T + (float)v.holdSeconds, (float)v.targetSpeed));
                    graph.Regions.Add(new ArSpeedTimeGraphGraphic.Region { T0 = T, T1 = T + (float)v.holdSeconds, V0 = (float)(v.targetSpeed - v.cruiseHalfBand), V1 = (float)(v.targetSpeed + v.cruiseHalfBand), Color = green });
                    graph.Boundaries.Add(T);
                    graph.GhostCorridor.Add(new Vector2(0f, (float)v.startSpeed)); graph.GhostCorridor.Add(new Vector2(T, (float)v.targetSpeed)); graph.GhostCorridor.Add(new Vector2(T + (float)v.holdSeconds, (float)v.targetSpeed));
                    break;
                default:
                    graph.TargetLine.Add(new Vector2(0f, (float)v.startSpeed)); graph.TargetLine.Add(new Vector2(T, (float)v.targetSpeed));
                    graph.Regions.Add(new ArSpeedTimeGraphGraphic.Region { T0 = T, T1 = T + 6f, V0 = 0f, V1 = (float)v.qualificationMax, Color = new Color(0.9f, 0.3f, 0.95f, 0.14f), Hatched = true });
                    graph.Regions.Add(new ArSpeedTimeGraphGraphic.Region { T0 = T - 0.3f, T1 = T, V0 = (float)v.qualificationMin, V1 = (float)v.qualificationMax, Color = new Color(0.3f, 0.65f, 1f, 0.3f) });
                    graph.Boundaries.Add(T);
                    graph.GhostCorridor.Add(new Vector2(0f, (float)v.startSpeed)); graph.GhostCorridor.Add(new Vector2(T, (float)v.targetSpeed)); graph.GhostCorridor.Add(new Vector2(T + 3.5f, 1f));
                    break;
            }
            LayoutLabels();
            if (titleText != null) titleText.text = v.kind == ArMissionKind.Landing ? "SPEED vs TIME (RETARDATION)" : "SPEED vs TIME (ACCELERATION)";
            if (targetLabel != null) targetLabel.text = v.kind == ArMissionKind.Landing ? "Target\n+5 m/s" : "Target\n" + ArFailureFeedbackFormatter.Num(v.targetSpeed, "0") + " m/s";
            if (phaseLabelA != null) phaseLabelA.text = v.kind == ArMissionKind.Landing ? "BRAKING" : (v.kind == ArMissionKind.Cruise ? "RAMP" : "LAUNCH");
            if (phaseLabelB != null) phaseLabelB.text = v.kind == ArMissionKind.Landing ? "FINAL" : (v.kind == ArMissionKind.Cruise ? "CRUISE" : string.Empty);
            PositionPhaseLabels(T);
            shownVersion = -1;
            Refresh(true);
        }

        /// <summary>Largest of 20, 50, 100, 200, 500, 1000 that keeps the axis to at most six intervals.</summary>
        public static float NiceTick(float max)
        {
            float[] ticks = { 20f, 50f, 100f, 200f, 500f, 1000f };
            foreach (float t in ticks) if (max / t <= 6.01f) return t;
            return 1000f;
        }

        /// <summary>Free-play configuration: speed or altitude against time, no target line for speed, a horizontal target line for altitude.</summary>
        public void ConfigureFree(ArRocketMissionDefinition def, ArRocketMissionVariant v, Channel ch)
        {
            definition = def; variant = v; channel = ch;
            if (graph == null) return;
            graph.maxTime = (float)v.graphMaxTime;
            graph.tickTime = Mathf.Max(1f, Mathf.Ceil(graph.maxTime / 8f));
            if (ch == Channel.Altitude)
            {
                float top = Mathf.Ceil((float)v.targetHeight * 1.15f / 100f) * 100f;
                graph.maxSpeed = top; graph.tickSpeed = NiceTick(top);
            }
            else { graph.maxSpeed = (float)v.graphMaxSpeed; graph.tickSpeed = (float)v.graphMaxAxisStep; }
            graph.Points.Clear(); graph.PointSegments.Clear();
            graph.TargetLine.Clear(); graph.Regions.Clear(); graph.Boundaries.Clear(); graph.GhostCorridor.Clear();
            graph.HighlightFrom = graph.HighlightTo = 0f;
            graph.ShowGhost = false;
            graph.ShowTargetLine = ch == Channel.Altitude;
            if (ch == Channel.Altitude)
            {
                graph.TargetLine.Add(new Vector2(0f, (float)v.targetHeight)); graph.TargetLine.Add(new Vector2(graph.maxTime, (float)v.targetHeight));
            }
            LayoutLabels();
            if (titleText != null) titleText.text = ch == Channel.Altitude ? "ALTITUDE vs TIME" : "SPEED vs TIME";
            if (yAxisTitle != null) yAxisTitle.text = ch == Channel.Altitude ? "Altitude\n(m)" : "Speed\n(m/s)";
            if (targetLabel != null)
            {
                targetLabel.text = ch == Channel.Altitude ? "Target\n" + ArFailureFeedbackFormatter.Num(v.targetHeight, "0") + " m" : string.Empty;
                if (ch == Channel.Altitude) targetLabel.rectTransform.anchoredPosition = graph.ToLocal(graph.maxTime * 0.86f, (float)v.targetHeight - graph.maxSpeed * 0.1f);
            }
            if (phaseLabelA != null) phaseLabelA.text = string.Empty;
            if (phaseLabelB != null) phaseLabelB.text = string.Empty;
            shownVersion = -1;
            Refresh(true);
        }

        void LayoutLabels()
        {
            for (int i = 0; i < yLabels.Length; i++)
            {
                if (yLabels[i] == null) continue;
                float v = i * graph.tickSpeed * Mathf.Max(1f, Mathf.Floor(graph.maxSpeed / graph.tickSpeed / Mathf.Max(1, yLabels.Length - 1)));
                bool on = v <= graph.maxSpeed + 1e-3f;
                yLabels[i].gameObject.SetActive(on);
                if (!on) continue;
                yLabels[i].text = ArFailureFeedbackFormatter.Num(v, "0");
                Vector2 p = graph.ToLocal(0f, v);
                var rt = yLabels[i].rectTransform;
                rt.anchoredPosition = new Vector2(p.x - 14f, p.y);
            }
            for (int i = 0; i < xLabels.Length; i++)
            {
                if (xLabels[i] == null) continue;
                float t = i * graph.tickTime;
                bool on = t <= graph.maxTime + 1e-3f;
                xLabels[i].gameObject.SetActive(on);
                if (!on) continue;
                xLabels[i].text = ArFailureFeedbackFormatter.Num(t, "0");
                Vector2 p = graph.ToLocal(t, 0f);
                xLabels[i].rectTransform.anchoredPosition = new Vector2(p.x, p.y - 16f);
            }
        }

        void PositionPhaseLabels(float boundary)
        {
            bool landing = variant != null && variant.kind == ArMissionKind.Landing;
            if (phaseLabelA != null) phaseLabelA.rectTransform.anchoredPosition = graph.ToLocal(boundary * 0.5f, graph.maxSpeed * 0.92f);
            if (phaseLabelB != null) phaseLabelB.rectTransform.anchoredPosition = graph.ToLocal(Mathf.Min(graph.maxTime, boundary + (graph.maxTime - boundary) * 0.5f), graph.maxSpeed * 0.92f);
            if (targetLabel != null) targetLabel.rectTransform.anchoredPosition = graph.ToLocal(graph.maxTime * 0.86f, graph.maxSpeed * (landing ? 0.66f : 0.8f));
        }

        /// <summary>Copies the telemetry buffer into the plot points when it changed.</summary>
        public void Refresh(bool force = false)
        {
            if (graph == null || recorder == null) return;
            if (!force && recorder.Version == shownVersion) return;
            shownVersion = recorder.Version;
            graph.Points.Clear(); graph.PointSegments.Clear();
            for (int i = 0; i < recorder.Count; i++)
            {
                var s = recorder[i];
                graph.Points.Add(new Vector2((float)s.MissionTime, (float)(channel == Channel.Altitude ? s.Distance : s.Speed)));
                graph.PointSegments.Add(s.Segment);
            }
            graph.Redraw();
        }

        /// <summary>Highlights the interval where the failure happened.</summary>
        public void Highlight(double from, double to)
        {
            if (graph == null) return;
            graph.HighlightFrom = (float)from; graph.HighlightTo = (float)to;
            graph.Redraw();
        }

        public void ClearHighlight() { Highlight(0, 0); }

        void LateUpdate() { if (followLive) Refresh(false); }
    }
}
