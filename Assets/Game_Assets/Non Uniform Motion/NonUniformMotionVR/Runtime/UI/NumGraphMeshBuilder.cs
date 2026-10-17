using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Maps (time, speed) to graph-local coordinates and builds one bounded ribbon mesh for the trace
    /// (no per-sample GameObjects).</summary>
    public static class NumGraphMeshBuilder
    {
        /// <summary>Graph-local point: origin at the bottom-left corner of a plot of the given size (metres).</summary>
        public static Vector2 Map(float time, float speed, Vector2 plotSize, float tMax, float vMax)
        {
            float x = tMax > 0f ? Mathf.Clamp01(time / tMax) * plotSize.x : 0f;
            float y = vMax > 0f ? Mathf.Clamp01(speed / vMax) * plotSize.y : 0f;
            return new Vector2(x, y);
        }

        public static float NiceMax(float value, float step, float minimum)
        {
            if (step <= 0f) step = 1f;
            return Mathf.Max(minimum, Mathf.Ceil(Mathf.Max(0f, value) / step) * step);
        }

        /// <summary>Keeps every point if under the budget; otherwise thins evenly while keeping the first, last,
        /// the global extrema and any index listed in <paramref name="keep"/> (checkpoints).</summary>
        public static List<int> Downsample(IList<Vector2> points, int budget, ICollection<int> keep)
        {
            var result = new List<int>();
            int n = points.Count;
            if (n <= budget || budget < 4) { for (int i = 0; i < n; i++) result.Add(i); return result; }
            int min = 0, max = 0;
            for (int i = 1; i < n; i++) { if (points[i].y < points[min].y) min = i; if (points[i].y > points[max].y) max = i; }
            var set = new SortedSet<int> { 0, n - 1, min, max };
            if (keep != null) foreach (var k in keep) if (k >= 0 && k < n) set.Add(k);
            float stride = (n - 1f) / (budget - set.Count);
            for (float f = 0f; f < n; f += stride) set.Add(Mathf.Min(n - 1, Mathf.RoundToInt(f)));
            result.AddRange(set);
            return result;
        }

        /// <summary>Rebuilds a flat ribbon (z = 0) through the points with the given width.</summary>
        public static void BuildRibbon(Mesh mesh, IList<Vector2> pts, IList<int> indices, float width, Vector2 offset)
        {
            mesh.Clear();
            int n = indices.Count;
            if (n < 2) return;
            var v = new Vector3[n * 2];
            var tri = new int[(n - 1) * 6];
            float h = width * 0.5f;
            for (int k = 0; k < n; k++)
            {
                Vector2 p = pts[indices[k]];
                Vector2 a = pts[indices[Mathf.Max(0, k - 1)]], b = pts[indices[Mathf.Min(n - 1, k + 1)]];
                Vector2 d = (b - a);
                d = d.sqrMagnitude > 1e-10f ? d.normalized : Vector2.right;
                Vector2 nrm = new Vector2(-d.y, d.x) * h;
                v[k * 2] = new Vector3(p.x + nrm.x + offset.x, p.y + nrm.y + offset.y, 0f);
                v[k * 2 + 1] = new Vector3(p.x - nrm.x + offset.x, p.y - nrm.y + offset.y, 0f);
            }
            for (int k = 0; k < n - 1; k++)
            {
                int i = k * 6, a = k * 2;
                tri[i] = a; tri[i + 1] = a + 2; tri[i + 2] = a + 1;
                tri[i + 3] = a + 1; tri[i + 4] = a + 2; tri[i + 5] = a + 3;
            }
            mesh.vertices = v;
            mesh.triangles = tri;
            mesh.RecalculateBounds();
        }
    }
}