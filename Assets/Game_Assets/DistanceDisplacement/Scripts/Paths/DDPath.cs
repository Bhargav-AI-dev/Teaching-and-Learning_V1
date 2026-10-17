using System.Collections.Generic;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>
    /// A walkable route as a dense world-space polyline on the ground (y = 0) with cumulative arc length.
    /// Every distance in the lesson (marker positions, HUD distance, validation) is measured along this
    /// polyline, never as a straight line.
    /// </summary>
    public sealed class DDPath : MonoBehaviour
    {
        public string pathId;
        public string displayName;
        public string letter;
        public Color color = Color.white;
        public float width = 1.8f;
        [Tooltip("dirt, stone or wood: chooses the footstep sound.")]
        public string surface = "dirt";
        [Tooltip("Added to the arc length when shown (Level 3 return path starts at 20 m).")]
        public float arcOffset;
        public Vector3[] controlPoints = new Vector3[0];
        public Vector3[] points = new Vector3[0];
        [SerializeField] float[] cumulative = new float[0];
        [Tooltip("Ribbon drawn just above the path; tinted when the path is highlighted.")]
        public Renderer glow;

        MaterialPropertyBlock block;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public float Length => cumulative != null && cumulative.Length > 0 ? cumulative[cumulative.Length - 1] : 0f;
        public Vector3 Start => points[0];
        public Vector3 End => points[points.Length - 1];

        public void SetPoints(IList<Vector3> polyline)
        {
            points = new Vector3[polyline.Count];
            for (int i = 0; i < polyline.Count; i++) points[i] = new Vector3(polyline[i].x, 0f, polyline[i].z);
            Rebuild();
        }

        public void Rebuild()
        {
            if (points == null || points.Length == 0) { cumulative = new float[0]; return; }
            cumulative = new float[points.Length];
            for (int i = 1; i < points.Length; i++) cumulative[i] = cumulative[i - 1] + Flat(points[i] - points[i - 1]).magnitude;
        }

        void Awake() { if (cumulative == null || cumulative.Length != points.Length) Rebuild(); }

        int Segment(float s)
        {
            int lo = 1, hi = cumulative.Length - 1;
            while (lo < hi) { int mid = (lo + hi) / 2; if (cumulative[mid] < s) lo = mid + 1; else hi = mid; }
            return Mathf.Clamp(lo, 1, cumulative.Length - 1);
        }

        public Vector3 PointAt(float s)
        {
            if (points.Length == 1) return points[0];
            s = Mathf.Clamp(s, 0f, Length);
            int i = Segment(s);
            float span = cumulative[i] - cumulative[i - 1];
            float t = span > 1e-6f ? (s - cumulative[i - 1]) / span : 0f;
            return Vector3.Lerp(points[i - 1], points[i], t);
        }

        public Vector3 TangentAt(float s)
        {
            if (points.Length < 2) return Vector3.forward;
            int i = Segment(Mathf.Clamp(s, 0f, Length));
            var d = Flat(points[i] - points[i - 1]);
            return d.sqrMagnitude > 1e-10f ? d.normalized : Vector3.forward;
        }

        /// <summary>Left-hand normal (to the left of the walking direction) on the ground plane.</summary>
        public Vector3 LeftAt(float s)
        {
            var t = TangentAt(s);
            return new Vector3(-t.z, 0f, t.x);
        }

        /// <summary>Arc length of the closest point on the path to p (XZ), searched only between sMin and sMax.</summary>
        public float Project(Vector3 p, out float lateral, float sMin = 0f, float sMax = float.MaxValue)
        {
            p.y = 0f;
            float best = float.MaxValue, bestS = 0f;
            for (int i = 1; i < points.Length; i++)
            {
                if (cumulative[i] < sMin || cumulative[i - 1] > sMax) continue;
                var a = points[i - 1]; var b = points[i];
                var ab = b - a; float len2 = ab.sqrMagnitude;
                float t = len2 > 1e-10f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2) : 0f;
                float s = Mathf.Lerp(cumulative[i - 1], cumulative[i], t);
                if (s < sMin || s > sMax) { s = Mathf.Clamp(s, sMin, sMax); }
                var q = PointAt(s);
                float d = (p - q).sqrMagnitude;
                if (d < best) { best = d; bestS = s; }
            }
            lateral = Mathf.Sqrt(best);
            return bestS;
        }

        public void SetGlow(Color c)
        {
            if (glow == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            glow.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            glow.SetPropertyBlock(block);
            glow.enabled = c.a > 0.001f;
        }

        public static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        public static float PolylineLength(IList<Vector3> pts)
        {
            float total = 0f;
            for (int i = 1; i < pts.Count; i++) total += Flat(pts[i] - pts[i - 1]).magnitude;
            return total;
        }

        /// <summary>Centripetal Catmull-Rom through the control points, sampled about every 'step' metres.</summary>
        public static List<Vector3> SampleCatmullRom(IList<Vector3> cp, float step = 0.05f)
        {
            var result = new List<Vector3>();
            int n = cp.Count;
            if (n < 2) { result.AddRange(cp); return result; }
            Vector3 P(int i) => i < 0 ? 2f * cp[0] - cp[1] : i >= n ? 2f * cp[n - 1] - cp[n - 2] : cp[i];
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 p0 = P(i - 1), p1 = P(i), p2 = P(i + 1), p3 = P(i + 2);
                float t0 = 0f;
                float t1 = t0 + Mathf.Sqrt(Mathf.Max(1e-6f, (p1 - p0).magnitude));
                float t2 = t1 + Mathf.Sqrt(Mathf.Max(1e-6f, (p2 - p1).magnitude));
                float t3 = t2 + Mathf.Sqrt(Mathf.Max(1e-6f, (p3 - p2).magnitude));
                int samples = Mathf.Max(8, Mathf.CeilToInt((p2 - p1).magnitude / step));
                for (int k = 0; k < samples; k++)
                {
                    float t = Mathf.Lerp(t1, t2, k / (float)samples);
                    var a1 = (t1 - t) / (t1 - t0) * p0 + (t - t0) / (t1 - t0) * p1;
                    var a2 = (t2 - t) / (t2 - t1) * p1 + (t - t1) / (t2 - t1) * p2;
                    var a3 = (t3 - t) / (t3 - t2) * p2 + (t - t2) / (t3 - t2) * p3;
                    var b1 = (t2 - t) / (t2 - t0) * a1 + (t - t0) / (t2 - t0) * a2;
                    var b2 = (t3 - t) / (t3 - t1) * a2 + (t - t1) / (t3 - t1) * a3;
                    result.Add((t2 - t) / (t2 - t1) * b1 + (t - t1) / (t2 - t1) * b2);
                }
            }
            result.Add(cp[n - 1]);
            return result;
        }

        /// <summary>Straight segments between corners (used for the Level 2 U-detour and Level 3 out-and-back).</summary>
        public static List<Vector3> SampleLines(IList<Vector3> corners, float step = 0.05f)
        {
            var result = new List<Vector3>();
            for (int i = 0; i < corners.Count - 1; i++)
            {
                int samples = Mathf.Max(1, Mathf.CeilToInt((corners[i + 1] - corners[i]).magnitude / step));
                for (int k = 0; k < samples; k++) result.Add(Vector3.Lerp(corners[i], corners[i + 1], k / (float)samples));
            }
            result.Add(corners[corners.Count - 1]);
            return result;
        }
    }
}
