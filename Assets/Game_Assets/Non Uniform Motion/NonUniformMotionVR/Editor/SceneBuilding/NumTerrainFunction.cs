using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Height field of the valley: a river winding away from the station into the mountains, a lake under the drop
    /// and the curve, grassy banks, rocky cliffs and a small mesa under the station. Ground is carved below the track
    /// so the rails always clear it.
    /// </summary>
    public sealed class NumTerrainFunction
    {
        readonly List<Vector3> track = new List<Vector3>();
        readonly float cell = 4f;
        readonly Dictionary<long, List<int>> grid = new Dictionary<long, List<int>>();

        public NumTerrainFunction(params NumTrackPath[] paths)
        {
            foreach (var path in paths)
                if (path != null)
                    for (float d = 0f; d < path.Length; d += 1f) track.Add(path.Evaluate(d).position);
            for (int i = 0; i < track.Count; i++)
            {
                long k = Key(Mathf.FloorToInt(track[i].x / cell), Mathf.FloorToInt(track[i].z / cell));
                if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<int>();
                l.Add(i);
            }
        }

        static long Key(int x, int z) { return ((long)x << 32) ^ (uint)z; }

        /// <summary>River centre-line x as a function of z (winds north toward the mountains).</summary>
        public static float RiverX(float z) { return 10f + 9f * Mathf.Sin(z * 0.035f) + (z > 60f ? (z - 60f) * 0.25f : 0f); }

        public static float Noise(float x, float z) { return Mathf.PerlinNoise(x * 0.045f + 13.1f, z * 0.045f + 7.7f) * 2f - 1f; }

        /// <summary>Water-carving factor 0 (dry) .. 1 (river/lake bed).</summary>
        public static float WaterFactor(float x, float z)
        {
            float rx = RiverX(z);
            float half = z < 20f ? 0f : 6.5f + Mathf.Clamp01((z - 20f) / 20f) * 2f;
            float river = z < 18f ? 0f : 1f - Mathf.Clamp01((Mathf.Abs(x - rx) - half) / 6f);
            float ex = (x - 16f) / 23f, ez = (z - 33f) / 11.5f;
            float lake = 1f - Mathf.Clamp01((Mathf.Sqrt(ex * ex + ez * ez) - 1f) * 3f);
            return Mathf.Max(river, lake);
        }

        public float RawHeight(float x, float z)
        {
            float n = Noise(x, z);
            float land = 3.2f + n * 1.6f;
            // rising valley walls left/right and far hills
            float side = Mathf.Max(0f, Mathf.Abs(x - RiverX(z)) - 95f);
            land += side * 0.35f + Mathf.Max(0f, z - 235f) * 0.25f;
            // station mesa
            float m = new Vector2(x - 1f, z + 1f).magnitude;
            land = Mathf.Max(land, Mathf.Lerp(17.6f, land, Mathf.Clamp01((m - 6f) / 3f)));
            // foreground rocky ledge in the bottom corners of the station view
            float wf = WaterFactor(x, z);
            return Mathf.Lerp(land, -1.4f, Mathf.SmoothStep(0f, 1f, wf));
        }

        /// <summary>Height with clearance under the track (rail bottom 2 m above ground, or a lake bed).</summary>
        public float Height(float x, float z)
        {
            float h = RawHeight(x, z);
            int cx = Mathf.FloorToInt(x / cell), cz = Mathf.FloorToInt(z / cell);
            for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                {
                    if (!grid.TryGetValue(Key(cx + i, cz + j), out var l)) continue;
                    foreach (int k in l)
                    {
                        var p = track[k];
                        float d = new Vector2(p.x - x, p.z - z).magnitude;
                        if (d > 6f) continue;
                        float limit = p.y - 2.2f - Mathf.Max(0f, d - 2.5f) * -0.6f;
                        limit = p.y - 2.2f + Mathf.Max(0f, d - 2.5f) * 1.2f;
                        if (h > limit) h = limit;
                    }
                }
            return h;
        }

        public bool IsNearTrack(float x, float z, float radius)
        {
            int cx = Mathf.FloorToInt(x / cell), cz = Mathf.FloorToInt(z / cell);
            int r = Mathf.CeilToInt(radius / cell);
            for (int i = -r; i <= r; i++)
                for (int j = -r; j <= r; j++)
                    if (grid.TryGetValue(Key(cx + i, cz + j), out var l))
                        foreach (int k in l) if (new Vector2(track[k].x - x, track[k].z - z).sqrMagnitude < radius * radius) return true;
            return false;
        }
    }
}