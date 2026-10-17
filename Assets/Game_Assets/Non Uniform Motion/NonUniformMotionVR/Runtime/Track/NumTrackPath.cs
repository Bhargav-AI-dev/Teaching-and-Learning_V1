using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Authored ride centreline: a closed centripetal Catmull-Rom spline through <see cref="knots"/>, parameterised by
    /// arc length. Provides position, tangent, up, banking, curvature and the active section by metres travelled.
    /// Knots are in this transform's local space; frames are returned in world space.
    /// </summary>
    [ExecuteAlways]
    public sealed class NumTrackPath : MonoBehaviour
    {
        public const float Resolution = 0.05f;

        public List<NumTrackKnot> knots = new List<NumTrackKnot>();
        public List<NumTrackSectionDefinition> sections = new List<NumTrackSectionDefinition>();
        public bool closed = true;
        [Tooltip("Speed used to choose automatic banking, m/s.")]
        public float bankDesignSpeed = 11f;
        public float maxBankDegrees = 22f;
        [Tooltip("Banking is averaged over this length so it never snaps, metres.")]
        public float bankSmoothing = 6f;

        NumArcLengthTable table;
        Vector3[] pos, tan, up;
        float[] bank, curv;
        int builtHash;

        public float Length { get { EnsureBuilt(); return table.Length; } }
        public NumArcLengthTable ArcTable { get { EnsureBuilt(); return table; } }
        public int SegmentCount => closed ? knots.Count : knots.Count - 1;

        void OnEnable() { builtHash = 0; }

        int ComputeHash()
        {
            unchecked
            {
                int h = 17 + knots.Count * 31 + (closed ? 7 : 3);
                foreach (var k in knots) h = h * 31 + k.position.GetHashCode() + (int)(k.extraBankDegrees * 100f);
                h = h * 31 + bankDesignSpeed.GetHashCode() + maxBankDegrees.GetHashCode() + bankSmoothing.GetHashCode();
                return h == 0 ? 1 : h;
            }
        }

        public void Rebuild() { builtHash = 0; EnsureBuilt(); }

        void EnsureBuilt()
        {
            int h = ComputeHash();
            if (h == builtHash && table != null) return;
            builtHash = h;
            if (knots.Count < 4) { table = new NumArcLengthTable(_ => Vector3.zero, 1f, 2); return; }
            table = new NumArcLengthTable(LocalPositionAtParameter, SegmentCount, SegmentCount * 400);
            int n = Mathf.Max(2, Mathf.CeilToInt(table.Length / Resolution) + 1);
            pos = new Vector3[n]; tan = new Vector3[n]; up = new Vector3[n]; bank = new float[n]; curv = new float[n];
            for (int i = 0; i < n; i++) pos[i] = LocalPositionAtParameter(table.ParameterAtDistance(Mathf.Min(i * Resolution, table.Length)));
            for (int i = 0; i < n; i++)
            {
                Vector3 a = pos[Prev(i, n)], b = pos[Next(i, n)];
                Vector3 t = b - a;
                tan[i] = t.sqrMagnitude > 1e-10f ? t.normalized : Vector3.forward;
            }
            var heading = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 tp = tan[Prev(i, n)], tn = tan[Next(i, n)];
                float ds = 2f * Resolution;
                curv[i] = (tn - tp).magnitude / ds;
                float hp = Mathf.Atan2(tp.x, tp.z), hn = Mathf.Atan2(tn.x, tn.z);
                float dh = Mathf.DeltaAngle(hp * Mathf.Rad2Deg, hn * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                float horizontal = Mathf.Sqrt(tan[i].x * tan[i].x + tan[i].z * tan[i].z);
                heading[i] = horizontal > 0.2f ? dh / ds : 0f; // signed horizontal curvature, + = right turn
            }
            int w = Mathf.Max(1, Mathf.RoundToInt(bankSmoothing / Resolution));
            var raw = new float[n];
            for (int i = 0; i < n; i++)
                raw[i] = Mathf.Clamp(Mathf.Atan(bankDesignSpeed * bankDesignSpeed * heading[i] / 9.81f) * Mathf.Rad2Deg, -maxBankDegrees, maxBankDegrees);
            for (int i = 0; i < n; i++)
            {
                float sum = 0f; int c = 0;
                for (int k = -w; k <= w; k += 4)
                {
                    int j = i + k;
                    if (closed) j = ((j % n) + n) % n; else if (j < 0 || j >= n) continue;
                    sum += raw[j]; c++;
                }
                float extra = ExtraBankAt(i * Resolution);
                bank[i] = Mathf.Clamp(sum / Mathf.Max(1, c) + extra, -maxBankDegrees, maxBankDegrees);
                Vector3 u0 = Vector3.up - tan[i] * Vector3.Dot(tan[i], Vector3.up);
                u0 = u0.sqrMagnitude > 1e-6f ? u0.normalized : Vector3.Cross(tan[i], Vector3.right).normalized;
                up[i] = Quaternion.AngleAxis(-bank[i], tan[i]) * u0;
            }
        }

        float ExtraBankAt(float distance)
        {
            if (knots.Count < 4) return 0f;
            // linear interpolation of per-knot extra bank between knot distances
            float best = 0f;
            int segs = SegmentCount;
            for (int i = 0; i < segs; i++)
            {
                float d0 = table.DistanceAtParameter(i), d1 = table.DistanceAtParameter(i + 1);
                if (distance >= d0 && distance <= d1)
                {
                    float t = d1 > d0 ? (distance - d0) / (d1 - d0) : 0f;
                    best = Mathf.Lerp(knots[i].extraBankDegrees, knots[(i + 1) % knots.Count].extraBankDegrees, t);
                    break;
                }
            }
            return best;
        }

        int Prev(int i, int n) { return i > 0 ? i - 1 : (closed ? n - 2 : 0); }
        int Next(int i, int n) { return i < n - 1 ? i + 1 : (closed ? 1 : n - 1); }

        /// <summary>Raw spline position (local space) at parameter u in [0, SegmentCount].</summary>
        public Vector3 LocalPositionAtParameter(float u)
        {
            int count = knots.Count;
            int segs = SegmentCount;
            u = Mathf.Clamp(u, 0f, segs);
            int i = Mathf.Min((int)u, segs - 1);
            float t = u - i;
            Vector3 p1 = K(i), p2 = K(i + 1);
            Vector3 p0 = closed || i > 0 ? K(i - 1) : 2f * p1 - p2;
            Vector3 p3 = closed || i + 2 < count ? K(i + 2) : 2f * p2 - p1;
            return CentripetalCatmullRom(p0, p1, p2, p3, t);
        }

        Vector3 K(int i)
        {
            int n = knots.Count;
            return knots[((i % n) + n) % n].position;
        }

        public static Vector3 CentripetalCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t0 = 0f;
            float t1 = t0 + Mathf.Sqrt(Mathf.Max(1e-4f, (p1 - p0).magnitude));
            float t2 = t1 + Mathf.Sqrt(Mathf.Max(1e-4f, (p2 - p1).magnitude));
            float t3 = t2 + Mathf.Sqrt(Mathf.Max(1e-4f, (p3 - p2).magnitude));
            float tt = Mathf.Lerp(t1, t2, t);
            Vector3 a1 = (t1 - tt) / (t1 - t0) * p0 + (tt - t0) / (t1 - t0) * p1;
            Vector3 a2 = (t2 - tt) / (t2 - t1) * p1 + (tt - t1) / (t2 - t1) * p2;
            Vector3 a3 = (t3 - tt) / (t3 - t2) * p2 + (tt - t2) / (t3 - t2) * p3;
            Vector3 b1 = (t2 - tt) / (t2 - t0) * a1 + (tt - t0) / (t2 - t0) * a2;
            Vector3 b2 = (t3 - tt) / (t3 - t1) * a2 + (tt - t1) / (t3 - t1) * a3;
            return (t2 - tt) / (t2 - t1) * b1 + (tt - t1) / (t2 - t1) * b2;
        }

        public float Wrap(float distance)
        {
            float L = Length;
            if (!closed) return Mathf.Clamp(distance, 0f, L);
            distance %= L;
            return distance < 0f ? distance + L : distance;
        }

        /// <summary>Frame at a distance along the path (world space). Distances beyond the length wrap on closed paths.</summary>
        public NumPathFrame Evaluate(float distance)
        {
            EnsureBuilt();
            var f = new NumPathFrame { distance = distance };
            if (pos == null || pos.Length < 2) { f.position = transform.position; f.tangent = transform.forward; f.up = transform.up; f.right = transform.right; f.sectionIndex = -1; return f; }
            float d = Wrap(distance);
            float x = d / Resolution;
            int i = Mathf.Clamp((int)x, 0, pos.Length - 2);
            float t = Mathf.Clamp01(x - i);
            Vector3 lp = Vector3.LerpUnclamped(pos[i], pos[i + 1], t);
            Vector3 lt = Vector3.Slerp(tan[i], tan[i + 1], t).normalized;
            Vector3 lu = Vector3.Slerp(up[i], up[i + 1], t);
            lu = (lu - lt * Vector3.Dot(lu, lt)).normalized;
            f.position = transform.TransformPoint(lp);
            f.tangent = transform.TransformDirection(lt);
            f.up = transform.TransformDirection(lu);
            f.right = Vector3.Cross(f.up, f.tangent).normalized;
            f.bankDegrees = Mathf.Lerp(bank[i], bank[i + 1], t);
            f.curvature = Mathf.Lerp(curv[i], curv[i + 1], t) / Mathf.Max(1e-4f, transform.lossyScale.x);
            f.sectionIndex = SectionIndexAt(d);
            return f;
        }

        public Vector3 PositionAt(float distance) { return Evaluate(distance).position; }
        public Vector3 TangentAt(float distance) { return Evaluate(distance).tangent; }

        public int SectionIndexAt(float distance)
        {
            float d = Wrap(distance);
            for (int i = 0; i < sections.Count; i++) if (sections[i].Contains(d)) return i;
            return -1;
        }

        public NumTrackSectionDefinition SectionAt(float distance)
        {
            int i = SectionIndexAt(distance);
            return i >= 0 ? sections[i] : null;
        }

        public NumTrackSectionDefinition FindSection(string id)
        {
            foreach (var s in sections) if (s.id == id) return s;
            return null;
        }

        /// <summary>Distance along the path of the knot with this name (or -1).</summary>
        public float KnotDistance(string knotName)
        {
            EnsureBuilt();
            for (int i = 0; i < knots.Count; i++) if (knots[i].name == knotName) return table.DistanceAtParameter(i);
            return -1f;
        }

        /// <summary>Distance of the highest point between two distances (used for crest checkpoints).</summary>
        public float HighestPointBetween(float from, float to)
        {
            float best = from, bestY = float.MinValue;
            for (float d = from; d <= to; d += Resolution)
            {
                float y = Evaluate(d).position.y;
                if (y > bestY) { bestY = y; best = d; }
            }
            return best;
        }

        void OnDrawGizmos()
        {
            if (knots.Count < 4) return;
            EnsureBuilt();
            float L = table.Length;
            Vector3 prev = Evaluate(0f).position;
            for (float d = 1f; d <= L; d += 1f)
            {
                var f = Evaluate(d);
                var s = SectionAt(d);
                Gizmos.color = s != null ? s.color : Color.white;
                Gizmos.DrawLine(prev, f.position);
                if (Mathf.Repeat(d, 10f) < 1f)
                {
                    Gizmos.color = Color.yellow; Gizmos.DrawLine(f.position, f.position + f.tangent * 2f);
                    Gizmos.color = Color.green; Gizmos.DrawLine(f.position, f.position + f.up * 1.5f);
                }
                prev = f.position;
            }
            Gizmos.color = Color.magenta;
            foreach (var k in knots) Gizmos.DrawWireSphere(transform.TransformPoint(k.position), 0.4f);
            Gizmos.color = Color.red;
            foreach (var s in sections) { Gizmos.DrawWireCube(Evaluate(s.startDistance).position, Vector3.one * 0.8f); }
        }
    }
}