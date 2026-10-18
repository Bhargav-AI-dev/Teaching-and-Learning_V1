using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// One bounded uGUI mesh that draws the whole speed-versus-time graph: grid, axes, target line / corridor, phase boundaries,
    /// shaded regions, the current-run line (coloured and marker-shaped per segment), checkpoint markers and the current point.
    /// No GameObject is created per sample; the vertex buffer is rebuilt only when the data version changes.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ArSpeedTimeGraphGraphic : MaskableGraphic
    {
        public struct Region
        {
            public float T0, V0, T1, V1;
            public Color Color;
            public bool Hatched;
        }

        // layout (fractions of the rect)
        public float marginLeft = 0.13f, marginRight = 0.05f, marginBottom = 0.19f, marginTop = 0.09f;

        // axes
        public float maxTime = 6f;
        public float maxSpeed = 30f;
        public float tickTime = 1f;
        public float tickSpeed = 5f;

        // style (pixels in canvas units)
        public float lineWidth = 5f;
        public float gridWidth = 1.5f;
        public float axisWidth = 3f;
        public float markerRadius = 6.5f;
        public Color gridColor = new Color(0.35f, 0.5f, 0.75f, 0.35f);
        public Color axisColor = new Color(0.95f, 0.97f, 1f, 1f);
        public Color targetColor = new Color(0.4f, 0.95f, 1f, 0.9f);
        public Color boundaryColor = new Color(1f, 1f, 1f, 0.55f);
        public Color highlightColor = new Color(1f, 0.3f, 0.25f, 0.30f);
        public Color currentColor = new Color(1f, 0.92f, 0.3f, 1f);

        public readonly List<Vector2> Points = new List<Vector2>(1024);
        public readonly List<ArMissionSegment> PointSegments = new List<ArMissionSegment>(1024);
        public readonly List<Vector2> TargetLine = new List<Vector2>(8);
        public readonly List<Region> Regions = new List<Region>(8);
        public readonly List<float> Boundaries = new List<float>(4);
        public readonly List<Vector2> GhostCorridor = new List<Vector2>(8);
        public float HighlightFrom, HighlightTo;
        public bool ShowTargetLine = true;
        public bool ShowCurrent = true;
        public bool ShowGhost;

        public Color SegmentColor(ArMissionSegment s)
        {
            switch (s)
            {
                case ArMissionSegment.Ramp: return new Color(1f, 0.42f, 0.22f, 1f);      // red / orange
                case ArMissionSegment.Cruise: return new Color(0.3f, 0.95f, 0.6f, 1f);    // green / cyan
                case ArMissionSegment.Braking: return new Color(0.3f, 0.65f, 1f, 1f);     // blue
                case ArMissionSegment.FinalApproach: return new Color(0.95f, 0.35f, 0.95f, 1f); // magenta
                default: return new Color(0.9f, 0.9f, 0.9f, 1f);
            }
        }

        /// <summary>Plot area in the RectTransform's local coordinates.</summary>
        public Rect PlotRect
        {
            get
            {
                Rect r = rectTransform.rect;
                return new Rect(r.x + r.width * marginLeft, r.y + r.height * marginBottom,
                    r.width * (1f - marginLeft - marginRight), r.height * (1f - marginBottom - marginTop));
            }
        }

        public float TimeToX(float t) { Rect p = PlotRect; return p.x + p.width * Mathf.Clamp01(maxTime > 0f ? t / maxTime : 0f); }
        public float SpeedToY(float v) { Rect p = PlotRect; return p.y + p.height * Mathf.Clamp01(maxSpeed > 0f ? v / maxSpeed : 0f); }
        public Vector2 ToLocal(float t, float v) { return new Vector2(TimeToX(t), SpeedToY(v)); }

        /// <summary>Request a rebuild after the data lists were changed.</summary>
        public void Redraw() { SetVerticesDirty(); }

        // ------------------------------------------------------------------ mesh
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (rectTransform.rect.width < 1f || rectTransform.rect.height < 1f) return;
            Rect plot = PlotRect;

            for (int i = 0; i < Regions.Count; i++) DrawRegion(vh, Regions[i]);
            if (HighlightTo > HighlightFrom)
                FillRect(vh, ToLocal(HighlightFrom, 0f), ToLocal(HighlightTo, maxSpeed), highlightColor);

            if (tickTime > 0f)
                for (float t = tickTime; t <= maxTime + 1e-4f; t += tickTime)
                    Line(vh, ToLocal(t, 0f), ToLocal(t, maxSpeed), gridWidth, gridColor);
            if (tickSpeed > 0f)
                for (float v = tickSpeed; v <= maxSpeed + 1e-4f; v += tickSpeed)
                    Line(vh, ToLocal(0f, v), ToLocal(maxTime, v), gridWidth, gridColor);

            for (int i = 0; i < Boundaries.Count; i++)
                Dashed(vh, ToLocal(Boundaries[i], 0f), ToLocal(Boundaries[i], maxSpeed), gridWidth * 2f, boundaryColor, 9f, 7f);

            if (ShowTargetLine)
                for (int i = 0; i + 1 < TargetLine.Count; i++)
                    Dashed(vh, ToLocal(TargetLine[i].x, TargetLine[i].y), ToLocal(TargetLine[i + 1].x, TargetLine[i + 1].y), lineWidth * 0.7f, targetColor, 14f, 9f);
            if (ShowGhost)
                for (int i = 0; i + 1 < GhostCorridor.Count; i++)
                    Dashed(vh, ToLocal(GhostCorridor[i].x, GhostCorridor[i].y), ToLocal(GhostCorridor[i + 1].x, GhostCorridor[i + 1].y), lineWidth * 1.6f, new Color(0.4f, 1f, 1f, 0.3f), 20f, 6f);

            Line(vh, new Vector2(plot.xMin, plot.yMin), new Vector2(plot.xMin, plot.yMax), axisWidth, axisColor);
            Line(vh, new Vector2(plot.xMin, plot.yMin), new Vector2(plot.xMax, plot.yMin), axisWidth, axisColor);

            for (int i = 0; i + 1 < Points.Count; i++)
            {
                var seg = PointSegments[i + 1];
                Line(vh, ToLocal(Points[i].x, Points[i].y), ToLocal(Points[i + 1].x, Points[i + 1].y), lineWidth, SegmentColor(seg));
            }
            for (int i = 0; i < Points.Count; i++)
            {
                float t = Points[i].x;
                if (Mathf.Abs(t - Mathf.Round(t)) > 0.001f && i != 0) continue;
                DrawMarker(vh, ToLocal(t, Points[i].y), PointSegments[i], markerRadius, Color.white, SegmentColor(PointSegments[i]));
            }
            if (ShowCurrent && Points.Count > 0)
            {
                var last = Points[Points.Count - 1];
                Vector2 c = ToLocal(last.x, last.y);
                Dot(vh, c, markerRadius * 1.9f, 14, currentColor * new Color(1f, 1f, 1f, 0.45f), 0f);
                Dot(vh, c, markerRadius * 1.25f, 14, currentColor, 0f);
            }
        }

        void DrawRegion(VertexHelper vh, Region r)
        {
            Vector2 a = ToLocal(r.T0, r.V0), b = ToLocal(r.T1, r.V1);
            FillRect(vh, a, b, r.Color);
            if (r.Hatched)
            {
                float step = 14f;
                float x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x), y0 = Mathf.Min(a.y, b.y), y1 = Mathf.Max(a.y, b.y);
                Color hc = new Color(r.Color.r, r.Color.g, r.Color.b, Mathf.Clamp01(r.Color.a * 2.5f));
                for (float x = x0 - (y1 - y0); x < x1; x += step)
                {
                    Vector2 p0 = new Vector2(x, y0), p1 = new Vector2(x + (y1 - y0), y1);
                    if (ClipToRect(ref p0, ref p1, x0, y0, x1, y1)) Line(vh, p0, p1, 2f, hc);
                }
            }
        }

        static bool ClipToRect(ref Vector2 p0, ref Vector2 p1, float x0, float y0, float x1, float y1)
        {
            float t0 = 0f, t1 = 1f;
            float dx = p1.x - p0.x, dy = p1.y - p0.y;
            float[] p = { -dx, dx, -dy, dy };
            float[] q = { p0.x - x0, x1 - p0.x, p0.y - y0, y1 - p0.y };
            for (int i = 0; i < 4; i++)
            {
                if (Mathf.Approximately(p[i], 0f)) { if (q[i] < 0f) return false; }
                else
                {
                    float t = q[i] / p[i];
                    if (p[i] < 0f) { if (t > t1) return false; if (t > t0) t0 = t; }
                    else { if (t < t0) return false; if (t < t1) t1 = t; }
                }
            }
            Vector2 a = p0 + new Vector2(dx, dy) * t0, b = p0 + new Vector2(dx, dy) * t1;
            p0 = a; p1 = b;
            return true;
        }

        // ------------------------------------------------------------------ primitives
        static void FillRect(VertexHelper vh, Vector2 a, Vector2 b, Color c)
        {
            float x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x), y0 = Mathf.Min(a.y, b.y), y1 = Mathf.Max(a.y, b.y);
            Quad(vh, new Vector2(x0, y0), new Vector2(x0, y1), new Vector2(x1, y1), new Vector2(x1, y0), c);
        }

        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a, col, Vector2.zero); vh.AddVert(b, col, Vector2.zero); vh.AddVert(c, col, Vector2.zero); vh.AddVert(d, col, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }

        static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color col)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 1e-6f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * (width * 0.5f);
            Quad(vh, a - n, a + n, b + n, b - n, col);
        }

        static void Dashed(VertexHelper vh, Vector2 a, Vector2 b, float width, Color col, float dash, float gap)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1e-3f) return;
            Vector2 dir = d / len;
            for (float s = 0f; s < len; s += dash + gap)
                Line(vh, a + dir * s, a + dir * Mathf.Min(len, s + dash), width, col);
        }

        static void Dot(VertexHelper vh, Vector2 c, float radius, int sides, Color col, float rotationDeg)
        {
            int i = vh.currentVertCount;
            vh.AddVert(c, col, Vector2.zero);
            for (int k = 0; k < sides; k++)
            {
                float ang = (rotationDeg + k * 360f / sides) * Mathf.Deg2Rad;
                vh.AddVert(c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius, col, Vector2.zero);
            }
            for (int k = 0; k < sides; k++) vh.AddTriangle(i, i + 1 + k, i + 1 + (k + 1) % sides);
        }

        void DrawMarker(VertexHelper vh, Vector2 c, ArMissionSegment seg, float r, Color fill, Color outline)
        {
            int sides = 12; float rot = 0f;
            switch (seg)
            {
                case ArMissionSegment.Cruise: sides = 4; rot = 45f; break;
                case ArMissionSegment.Braking: sides = 4; rot = 0f; break;
                case ArMissionSegment.FinalApproach: sides = 3; rot = 90f; break;
                default: sides = 12; break;
            }
            Dot(vh, c, r * 1.35f, sides, outline, rot);
            Dot(vh, c, r * 0.8f, sides, fill, rot);
        }
    }
}
