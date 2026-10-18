using UnityEngine;
using UnityEngine.UI;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Segmented target-band meter: cells outside the target band are red, cells inside are green, a white needle marks
    /// the live value. Shape and position carry the meaning in addition to colour (tick marks and the needle pointer).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ArTargetBandGraphic : MaskableGraphic
    {
        public int cells = 40;
        public float rangeMin;
        public float rangeMax = 60f;
        public float bandMin = 38f;
        public float bandMax = 42f;
        public float value;
        public Color outsideColor = new Color(0.93f, 0.2f, 0.2f, 1f);
        public Color insideColor = new Color(0.25f, 0.95f, 0.45f, 1f);
        public Color needleColor = Color.white;
        /// <summary>Free-play levels have no target band: the cells are drawn in one neutral colour.</summary>
        public bool neutralMode;
        public Color neutralColor = new Color(0.25f, 0.7f, 0.95f, 1f);
        public float cellGap = 2f;
        public float needleWidth = 6f;

        float shownValue = float.NaN;

        /// <summary>Sets the range and band (and redraws when anything changed).</summary>
        public void SetRange(float min, float max, float bMin, float bMax)
        {
            if (Mathf.Approximately(rangeMin, min) && Mathf.Approximately(rangeMax, max) && Mathf.Approximately(bandMin, bMin) && Mathf.Approximately(bandMax, bMax)) return;
            rangeMin = min; rangeMax = max; bandMin = bMin; bandMax = bMax;
            shownValue = float.NaN;
            SetVerticesDirty();
        }

        /// <summary>Sets the live value; the mesh is rebuilt only when the needle cell changes.</summary>
        public void SetValue(float v)
        {
            float q = Mathf.Round(Mathf.Clamp(v, rangeMin, rangeMax) / Mathf.Max(0.001f, (rangeMax - rangeMin)) * (cells * 4f));
            if (!float.IsNaN(shownValue) && Mathf.Approximately(shownValue, q)) { value = v; return; }
            shownValue = q;
            value = v;
            SetVerticesDirty();
        }

        public float NormalizedValue { get { return Mathf.InverseLerp(rangeMin, rangeMax, value); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width < 1f || r.height < 1f) return;
            int n = Mathf.Max(4, cells);
            float cw = r.width / n;
            float needleNorm = Mathf.InverseLerp(rangeMin, rangeMax, value);
            for (int i = 0; i < n; i++)
            {
                float t0 = (float)i / n, t1 = (float)(i + 1) / n;
                float mid = Mathf.Lerp(rangeMin, rangeMax, (t0 + t1) * 0.5f);
                bool inside = mid >= bandMin && mid <= bandMax;
                Color c = inside ? insideColor : (neutralMode ? neutralColor : outsideColor);
                if (t1 > needleNorm + 1e-4f) c = new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f, 1f);
                float x0 = r.x + cw * i + cellGap * 0.5f, x1 = r.x + cw * (i + 1) - cellGap * 0.5f;
                float h = inside || neutralMode ? r.height : r.height * 0.82f;
                float y0 = r.y + (r.height - h) * 0.5f;
                Quad(vh, new Vector2(x0, y0), new Vector2(x0, y0 + h), new Vector2(x1, y0 + h), new Vector2(x1, y0), c);
            }
            // needle: a bar with a pointer triangle above it
            float nx = r.x + r.width * needleNorm;
            Quad(vh, new Vector2(nx - needleWidth * 0.5f, r.y - r.height * 0.1f), new Vector2(nx - needleWidth * 0.5f, r.yMax + r.height * 0.1f),
                new Vector2(nx + needleWidth * 0.5f, r.yMax + r.height * 0.1f), new Vector2(nx + needleWidth * 0.5f, r.y - r.height * 0.1f), needleColor);
            int i0 = vh.currentVertCount;
            float ty = r.yMax + r.height * 0.1f;
            vh.AddVert(new Vector2(nx - needleWidth * 1.4f, ty + r.height * 0.45f), needleColor, Vector2.zero);
            vh.AddVert(new Vector2(nx + needleWidth * 1.4f, ty + r.height * 0.45f), needleColor, Vector2.zero);
            vh.AddVert(new Vector2(nx, ty), needleColor, Vector2.zero);
            vh.AddTriangle(i0, i0 + 1, i0 + 2);
        }

        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a, col, Vector2.zero); vh.AddVert(b, col, Vector2.zero); vh.AddVert(c, col, Vector2.zero); vh.AddVert(d, col, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
