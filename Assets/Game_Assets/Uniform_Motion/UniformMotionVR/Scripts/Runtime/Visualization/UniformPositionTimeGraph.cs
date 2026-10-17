using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Compact position-time graph. Uniform motion is a straight line whose slope is the signed velocity;
    /// a stationary target is a horizontal line. Driven only from the same analytic values as the bodies.</summary>
    public sealed class UniformPositionTimeGraph : MonoBehaviour
    {
        [SerializeField] internal GameObject root;
        [SerializeField] internal Vector2 plotSize = new Vector2(1.0f, 0.62f);
        [SerializeField] internal LineRenderer targetLine;
        [SerializeField] internal LineRenderer ballLine;
        [SerializeField] internal Transform markerPoint;
        [SerializeField] internal Transform correctPoint;
        [SerializeField] internal TextMeshPro[] timeTicks = new TextMeshPro[0];
        [SerializeField] internal TextMeshPro[] positionTicks = new TextMeshPro[0];
        [SerializeField] internal TextMeshPro yAxisLabel;
        [SerializeField] internal TextMeshPro caption;

        float tMax = 6f, xMax = 12f;

        public float TMax => tMax;
        public float XMax => xMax;

        public void SetVisible(bool visible) { if (root != null && root.activeSelf != visible) root.SetActive(visible); }

        public void Configure(float maxTime, float maxPosition, string yLabel, string title)
        {
            tMax = Mathf.Max(1f, Mathf.Ceil(maxTime));
            xMax = Mathf.Max(1f, maxPosition);
            for (int i = 0; i < timeTicks.Length; i++)
            {
                if (timeTicks[i] == null) continue;
                float t = tMax * i / Mathf.Max(1, timeTicks.Length - 1);
                timeTicks[i].text = UniformMotionMath.Format(t);
            }
            for (int i = 0; i < positionTicks.Length; i++)
            {
                if (positionTicks[i] == null) continue;
                float x = xMax * i / Mathf.Max(1, positionTicks.Length - 1);
                positionTicks[i].text = UniformMotionMath.Format(x);
            }
            if (yAxisLabel != null) yAxisLabel.text = yLabel;
            if (caption != null) caption.text = title;
            Clear();
        }

        public Vector3 Map(float t, float x)
        {
            return new Vector3(Mathf.Clamp01(t / tMax) * plotSize.x - plotSize.x * 0.5f, Mathf.Clamp01(x / xMax) * plotSize.y - plotSize.y * 0.5f, -0.012f);
        }

        public void Clear()
        {
            if (targetLine != null) targetLine.enabled = false;
            if (ballLine != null) ballLine.enabled = false;
            if (markerPoint != null) markerPoint.gameObject.SetActive(false);
            if (correctPoint != null) correctPoint.gameObject.SetActive(false);
        }

        static void Line(LineRenderer lr, Vector3 a, Vector3 b)
        {
            if (lr == null) return;
            lr.enabled = true;
            lr.positionCount = 2;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
        }

        /// <summary>Target x(t) = x0 + v t from 0 to tEnd (a straight segment; horizontal when v = 0).</summary>
        public void PlotTarget(float x0, float v, float tEnd)
        {
            tEnd = Mathf.Clamp(tEnd, 0f, tMax);
            Line(targetLine, Map(0f, x0), Map(tEnd, x0 + v * tEnd));
        }

        /// <summary>Ball distance from the launcher s(t) = v t from 0 to tEnd.</summary>
        public void PlotBall(float speed, float tEnd)
        {
            tEnd = Mathf.Clamp(tEnd, 0f, tMax);
            Line(ballLine, Map(0f, 0f), Map(tEnd, speed * tEnd));
        }

        public void ShowMarker(float t, float x) { Point(markerPoint, t, x); }
        public void ShowCorrect(float t, float x) { Point(correctPoint, t, x); }

        void Point(Transform p, float t, float x)
        {
            if (p == null) return;
            p.gameObject.SetActive(true);
            p.localPosition = Map(t, x) + new Vector3(0f, 0f, -0.004f);
        }

        /// <summary>Slope of the plotted target line in metres per second (equals the signed velocity).</summary>
        public float TargetSlope()
        {
            if (targetLine == null || !targetLine.enabled) return 0f;
            Vector3 a = targetLine.GetPosition(0), b = targetLine.GetPosition(1);
            float dt = (b.x - a.x) / plotSize.x * tMax;
            float dx = (b.y - a.y) / plotSize.y * xMax;
            return dt > 1e-5f ? dx / dt : 0f;
        }
    }
}