using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using MK = TeachingAndLearning.NonUniformMotionVR.EditorTools.NumMeshKit;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Bright low-poly mountain valley like the reference: terrain with cliffs, river and lake, angular
    /// tan/mauve/blue-grey mountains, layered pines, soft clouds, wooden trestle bridges, stone tunnel mouths, fences,
    /// the station deck and the pack's coasters as background rides. Everything is generated or from the permitted GLBs.</summary>
    public static class NumEnvironmentBuilder
    {
        static System.Random rng;
        static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        static MeshRenderer Put(Transform parent, string name, Mesh mesh, Material[] mats, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            go.isStatic = true;
            return mr;
        }

        public static void Build(Transform env, NumTrackPath path, NumTerrainFunction terrain)
        {
            rng = new System.Random(6);
            var pal = NumMaterialLibraryBuilder.Materials();
            Transform T(string n) { var t = env.Find(n); if (t == null) { t = new GameObject(n).transform; t.SetParent(env, false); } return t; }
            BuildTerrain(T("ProceduralTerrain"), terrain, pal);
            BuildWater(T("Water"), pal);
            BuildMountains(T("Mountains"), pal, terrain);
            BuildTrees(T("Trees"), terrain, path, pal);
            BuildClouds(T("Clouds"), pal);
            BuildBridges(T("Bridges"), terrain, pal);
            BuildTunnels(T("Tunnels"), terrain, pal);
            BuildStationAndFences(T("StationDeck"), path, terrain, pal);
            BuildBackgroundCoasters(T("ImportedTrackVisual"), terrain, pal);
        }

        // ------------------------------------------------------------------ terrain

        static void BuildTerrain(Transform parent, NumTerrainFunction terrain, NumMaterialLibraryBuilder.Palette pal)
        {
            const float size = 360f, step = 3f;
            Vector3 origin = new Vector3(-size / 2f, 0f, -110f);
            int n = Mathf.RoundToInt(size / step);
            var h = new float[n + 1, n + 1];
            for (int i = 0; i <= n; i++) for (int j = 0; j <= n; j++)
                {
                    float x = origin.x + i * step, z = origin.z + j * step;
                    float jitter = NumTerrainFunction.Noise(x * 3.1f, z * 2.7f) * 0.35f;
                    h[i, j] = terrain.Height(x, z) + jitter;
                }
            int chunks = 4;
            int per = n / chunks;
            for (int cx = 0; cx < chunks; cx++)
                for (int cz = 0; cz < chunks; cz++)
                {
                    var b = new MK.Builder();
                    for (int i = cx * per; i < (cx + 1) * per; i++)
                        for (int j = cz * per; j < (cz + 1) * per; j++)
                        {
                            Vector3 a = new Vector3(origin.x + i * step, h[i, j], origin.z + j * step);
                            Vector3 bq = new Vector3(origin.x + (i + 1) * step, h[i + 1, j], origin.z + j * step);
                            Vector3 c = new Vector3(origin.x + (i + 1) * step, h[i + 1, j + 1], origin.z + (j + 1) * step);
                            Vector3 d = new Vector3(origin.x + i * step, h[i, j + 1], origin.z + (j + 1) * step);
                            Tri(b, a, d, c); Tri(b, a, c, bq);
                        }
                    var mesh = MK.Store(b.ToMesh($"NUM_Terrain_{cx}_{cz}"), $"NUM_Terrain_{cx}_{cz}");
                    var mr = Put(parent, $"Terrain_{cx}_{cz}", mesh, new[] { pal.grass, pal.grassLight, pal.cliff, pal.rockMauve, pal.sand });
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                    var col = mr.gameObject.AddComponent<MeshCollider>();
                    col.sharedMesh = mesh;
                }
        }

        static void Tri(MK.Builder b, Vector3 a, Vector3 c, Vector3 d)
        {
            Vector3 nrm = Vector3.Cross(c - a, d - a).normalized;
            float y = (a.y + c.y + d.y) / 3f;
            int sub;
            if (y < 0.6f) sub = 4;                       // sand / wet bank
            else if (nrm.y < 0.72f) sub = y > 9f ? 3 : 2; // cliffs (mauve high, tan low)
            else sub = Mathf.PerlinNoise(a.x * 0.03f + 3.3f, a.z * 0.03f + 9.1f) > 0.58f ? 1 : 0;
            b.Tri(a, c, d, sub);
        }

        static void BuildWater(Transform parent, NumMaterialLibraryBuilder.Palette pal)
        {
            var b = new MK.Builder();
            b.Quad(new Vector3(-180f, 0f, -110f), new Vector3(-180f, 0f, 250f), new Vector3(180f, 0f, 250f), new Vector3(180f, 0f, -110f));
            var mr = Put(parent, "WaterSurface", MK.Store(b.ToMesh("NUM_Water"), "NUM_Water"), new[] { pal.water }, false);
            mr.receiveShadows = true;
            // light foam strokes on the lake and river
            var f = new MK.Builder();
            for (int i = 0; i < 70; i++)
            {
                float z = R(22f, 140f);
                float x = NumTerrainFunction.RiverX(z) + R(-6f, 6f);
                if (i < 25) { float a = R(0f, Mathf.PI * 2f); x = 16f + Mathf.Cos(a) * 21f; z = 33f + Mathf.Sin(a) * 10.5f; }
                float len = R(1.2f, 3.5f), w = R(0.12f, 0.25f), yaw = R(-20f, 20f);
                var rot = Quaternion.Euler(0f, yaw, 0f);
                Vector3 c = new Vector3(x, 0.03f, z);
                f.Quad(c + rot * new Vector3(-w, 0, -len), c + rot * new Vector3(-w, 0, len), c + rot * new Vector3(w, 0, len), c + rot * new Vector3(w, 0, -len));
            }
            Put(parent, "WaterFoam", MK.Store(f.ToMesh("NUM_WaterFoam"), "NUM_WaterFoam"), new[] { pal.foam }, false);
        }

        // ------------------------------------------------------------------ mountains

        static void Peak(MK.Builder b, Vector3 basePos, float radius, float height, int sides, int subLow, int subHigh)
        {
            int rings = 3;
            var pts = new Vector3[rings + 1, sides];
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float rad = radius * (1f - t) * (1f - t * 0.15f) + radius * 0.05f;
                float y = height * Mathf.Pow(t, 0.9f);
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides + r * 0.4f;
                    float jr = rad * R(0.75f, 1.2f);
                    pts[r, s] = basePos + new Vector3(Mathf.Cos(a) * jr, y + R(-0.08f, 0.08f) * height * (r > 0 ? 1f : 0f), Mathf.Sin(a) * jr);
                }
            }
            Vector3 top = basePos + new Vector3(R(-0.1f, 0.1f) * radius, height * R(1.02f, 1.12f), R(-0.1f, 0.1f) * radius);
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int s1 = (s + 1) % sides;
                    int sub = r < 1 ? subLow : subHigh;
                    b.Tri(pts[r, s], pts[r + 1, s], pts[r + 1, s1], sub);
                    b.Tri(pts[r, s], pts[r + 1, s1], pts[r, s1], sub);
                }
            for (int s = 0; s < sides; s++) b.Tri(pts[rings, s], top, pts[rings, (s + 1) % sides], subHigh);
        }

        static void BuildMountains(Transform parent, NumMaterialLibraryBuilder.Palette pal, NumTerrainFunction terrain)
        {
            var b = new MK.Builder();
            // near angular peaks around the valley (tan / mauve)
            for (int i = 0; i < 22; i++)
            {
                float ang = Mathf.Lerp(-80f, 80f, i / 21f) + R(-4f, 4f);
                float dist = R(105f, 150f);
                Vector3 p = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad) * dist, -2f, Mathf.Cos(ang * Mathf.Deg2Rad) * dist + 25f);
                float rad = R(16f, 30f), hgt = R(28f, 58f);
                if (terrain.IsNearTrack(p.x, p.z, rad + 12f)) continue;
                Peak(b, p, rad, hgt, 7, 0, 1);
            }
            // side cliffs closer in (like the reference's rock towers)
            for (int i = 0; i < 10; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 p = new Vector3(side * R(85f, 110f), 0f, R(-10f, 95f));
                float rad2 = R(8f, 14f), hgt2 = R(18f, 32f);
                if (terrain.IsNearTrack(p.x, p.z, rad2 + 12f)) continue;
                Peak(b, p, rad2, hgt2, 6, 0, 1);
            }
            Put(parent, "MountainsNear", MK.Store(b.ToMesh("NUM_MountainsNear"), "NUM_MountainsNear"), new[] { pal.mountainNear, pal.mountainMid });
            var far = new MK.Builder();
            for (int i = 0; i < 18; i++)
            {
                float ang = Mathf.Lerp(-95f, 95f, i / 17f) + R(-3f, 3f);
                float dist = R(200f, 260f);
                Vector3 p = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad) * dist, -4f, Mathf.Cos(ang * Mathf.Deg2Rad) * dist + 20f);
                Peak(far, p, R(30f, 50f), R(55f, 95f), 8, 0, 0);
            }
            Put(parent, "MountainsFar", MK.Store(far.ToMesh("NUM_MountainsFar"), "NUM_MountainsFar"), new[] { pal.mountainFar }, false);
        }

        // ------------------------------------------------------------------ trees

        static void Pine(MK.Builder b, Vector3 p, float s, int crown)
        {
            b.Cylinder(p, p + Vector3.up * 1.1f * s, 0.18f * s, 0.14f * s, 5, 0, false);
            float y = 0.9f * s;
            for (int k = 0; k < 3; k++)
            {
                float r = (1.35f - k * 0.33f) * s, h = (1.7f - k * 0.2f) * s;
                b.Cylinder(p + Vector3.up * y, p + Vector3.up * (y + h), r, 0f, 6, crown == 1 && k == 2 ? 2 : crown, true);
                y += h * 0.55f;
            }
        }

        static void BuildTrees(Transform parent, NumTerrainFunction terrain, NumTrackPath path, NumMaterialLibraryBuilder.Palette pal)
        {
            var chunks = new Dictionary<int, MK.Builder>();
            int placed = 0;
            for (int i = 0; i < 4200 && placed < 900; i++)
            {
                float x = R(-150f, 150f), z = R(-60f, 170f);
                if (new Vector2(x, z).magnitude < 9f) continue;                       // keep the station clear
                if (z < 12f && Mathf.Abs(x) < 7f) continue;                            // keep the forward view clear
                if (NumTerrainFunction.WaterFactor(x, z) > 0.05f) continue;
                if (terrain.IsNearTrack(x, z, 3.5f)) continue;
                float y = terrain.Height(x, z);
                if (y < 0.8f) continue;
                float hx = terrain.Height(x + 1.5f, z), hz = terrain.Height(x, z + 1.5f);
                if (Mathf.Abs(hx - y) > 1.4f || Mathf.Abs(hz - y) > 1.4f) continue;   // no trees on cliffs
                int key = Mathf.FloorToInt((x + 150f) / 75f) * 10 + Mathf.FloorToInt((z + 60f) / 60f);
                if (!chunks.TryGetValue(key, out var b)) chunks[key] = b = new MK.Builder();
                float s = R(0.8f, 1.7f) * (z > 60f ? 1.25f : 1f);
                Pine(b, new Vector3(x, y - 0.1f, z), s, rng.NextDouble() < 0.4 ? 2 : 1);
                placed++;
            }
            foreach (var kv in chunks)
                Put(parent, "Pines_" + kv.Key, MK.Store(kv.Value.ToMesh("NUM_Pines_" + kv.Key), "NUM_Pines_" + kv.Key), new[] { pal.trunk, pal.pine, pal.pineLight });
        }

        static void BuildClouds(Transform parent, NumMaterialLibraryBuilder.Palette pal)
        {
            var sphere = MK.Sphere();
            for (int i = 0; i < 16; i++)
            {
                var c = new GameObject("Cloud_" + i).transform;
                c.SetParent(parent, false);
                float ang = R(-75f, 75f);
                float dist = R(150f, 240f);
                c.position = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad) * dist, R(55f, 95f), Mathf.Cos(ang * Mathf.Deg2Rad) * dist + 20f);
                int puffs = rng.Next(3, 6);
                for (int k = 0; k < puffs; k++)
                {
                    var go = new GameObject("Puff");
                    go.transform.SetParent(c, false);
                    go.transform.localPosition = new Vector3(k * R(5f, 8f) - puffs * 3f, R(-1f, 2f), R(-2f, 2f));
                    go.transform.localScale = new Vector3(R(10f, 16f), R(5f, 8f), R(8f, 11f));
                    go.AddComponent<MeshFilter>().sharedMesh = sphere;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = pal.cloud;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    go.isStatic = true;
                }
            }
        }

        // ------------------------------------------------------------------ bridges, tunnels, station

        static void BuildBridges(Transform parent, NumTerrainFunction terrain, NumMaterialLibraryBuilder.Palette pal)
        {
            foreach (float z in new[] { 78f, 112f })
            {
                var b = new MK.Builder();
                float rx = NumTerrainFunction.RiverX(z);
                float x0 = rx - 22f, x1 = rx + 22f, deck = 7.5f;
                b.Box(new Vector3(rx, deck, z), new Vector3(x1 - x0, 0.35f, 3.2f), Quaternion.identity, 0);
                for (float x = x0; x <= x1; x += 4f)
                {
                    float g = Mathf.Max(-1f, terrain.Height(x, z));
                    foreach (float side in new[] { -1.3f, 1.3f })
                    {
                        b.Beam(new Vector3(x, g, z + side), new Vector3(x, deck, z + side), 0.28f, 1);
                        b.Beam(new Vector3(x, deck + 0.2f, z + side), new Vector3(x, deck + 1.2f, z + side), 0.14f, 0);
                    }
                    b.Beam(new Vector3(x, g, z - 1.3f), new Vector3(x + 4f, deck, z - 1.3f), 0.14f, 1);
                    b.Beam(new Vector3(x + 4f, Mathf.Max(-1f, terrain.Height(x + 4f, z)), z + 1.3f), new Vector3(x, deck, z + 1.3f), 0.14f, 1);
                }
                b.Box(new Vector3(rx, deck + 1.2f, z - 1.3f), new Vector3(x1 - x0, 0.14f, 0.14f), Quaternion.identity, 0);
                b.Box(new Vector3(rx, deck + 1.2f, z + 1.3f), new Vector3(x1 - x0, 0.14f, 0.14f), Quaternion.identity, 0);
                Put(parent, "TrestleBridge_" + z, MK.Store(b.ToMesh("NUM_Bridge_" + z), "NUM_Bridge_" + z), new[] { pal.wood, pal.woodDark });
            }
        }

        static void BuildTunnels(Transform parent, NumTerrainFunction terrain, NumMaterialLibraryBuilder.Palette pal)
        {
            var spots = new[] { new Vector3(-30f, 0f, 46f), new Vector3(-8f, 0f, 66f), new Vector3(40f, 0f, 62f), new Vector3(95f, 0f, 25f) };
            int i = 0;
            foreach (var s in spots)
            {
                float y = Mathf.Max(1f, terrain.Height(s.x, s.z));
                var b = new MK.Builder();
                var rock = new MK.Builder();
                Vector3 c = new Vector3(s.x, y, s.z);
                float r = 2.6f;
                int seg = 10;
                for (int k = 0; k < seg; k++)
                {
                    float a0 = Mathf.PI * k / seg, a1 = Mathf.PI * (k + 1) / seg;
                    Vector3 p0 = c + new Vector3(Mathf.Cos(a0) * r, 2.2f + Mathf.Sin(a0) * r, 0f), p1 = c + new Vector3(Mathf.Cos(a1) * r, 2.2f + Mathf.Sin(a1) * r, 0f);
                    b.Box((p0 + p1) * 0.5f, new Vector3((p1 - p0).magnitude + 0.1f, 0.7f, 1.2f), Quaternion.FromToRotation(Vector3.right, p1 - p0), 0);
                }
                b.Box(c + new Vector3(-r, 1.1f, 0f), new Vector3(0.7f, 2.2f, 1.2f), Quaternion.identity, 0);
                b.Box(c + new Vector3(r, 1.1f, 0f), new Vector3(0.7f, 2.2f, 1.2f), Quaternion.identity, 0);
                b.Box(c + new Vector3(0f, 2.0f, 0.55f), new Vector3(r * 2f, 4.6f, 0.2f), Quaternion.identity, 1);
                rngPeakRock(rock, c + new Vector3(0f, 0f, 4.5f));
                var go = Put(parent, "TunnelMouth_" + i, MK.Store(b.ToMesh("NUM_Tunnel_" + i), "NUM_Tunnel_" + i), new[] { pal.stone, pal.tunnelDark }).gameObject;
                go.transform.rotation = Quaternion.identity;
                Put(parent, "TunnelHill_" + i, MK.Store(rock.ToMesh("NUM_TunnelHill_" + i), "NUM_TunnelHill_" + i), new[] { pal.cliff, pal.grass });
                i++;
            }
        }

        static void rngPeakRock(MK.Builder b, Vector3 basePos) { Peak(b, basePos, 9f, 9f, 7, 0, 1); }

        static void BuildStationAndFences(Transform parent, NumTrackPath path, NumTerrainFunction terrain, NumMaterialLibraryBuilder.Palette pal)
        {
            var b = new MK.Builder();
            float deckY = NumCourseDesign.StationRailY - 0.65f;
            // deck around the station track
            b.Box(new Vector3(0f, deckY, -1.5f), new Vector3(7.5f, 0.3f, 11f), Quaternion.identity, 0);
            for (float x = -3.4f; x <= 3.5f; x += 1.7f)
                for (float z = -7f; z <= 5f; z += 3f)
                {
                    float g = terrain.Height(x, z);
                    if (deckY - g > 0.3f) b.Beam(new Vector3(x, g, z), new Vector3(x, deckY, z), 0.3f, 1);
                }
            // fences along both sides of the deck (visible at the lower corners of the seat view)
            foreach (float side in new[] { -3.7f, 3.7f })
            {
                for (float z = -7f; z <= 4f; z += 1.5f) b.Box(new Vector3(side, deckY + 0.65f, z), new Vector3(0.16f, 1.1f, 0.16f), Quaternion.identity, 0);
                b.Box(new Vector3(side, deckY + 1.1f, -1.5f), new Vector3(0.12f, 0.12f, 11f), Quaternion.identity, 0);
                b.Box(new Vector3(side, deckY + 0.6f, -1.5f), new Vector3(0.1f, 0.1f, 11f), Quaternion.identity, 0);
            }
            Put(parent, "StationDeck", MK.Store(b.ToMesh("NUM_StationDeck"), "NUM_StationDeck"), new[] { pal.wood, pal.woodDark });
            // wooden fences on cliff edges and along banks (reference foreground)
            var f = new MK.Builder();
            var runs = new[] { (new Vector3(-26f, 0, -6f), new Vector3(-9f, 0, 14f)), (new Vector3(9f, 0, -2f), new Vector3(30f, 0, 14f)), (new Vector3(-44f, 0, 30f), new Vector3(-32f, 0, 58f)), (new Vector3(32f, 0, 48f), new Vector3(52f, 0, 70f)) };
            foreach (var run in runs)
            {
                Vector3 a = run.Item1, c = run.Item2;
                int posts = Mathf.CeilToInt((c - a).magnitude / 2.2f);
                Vector3 prev = Vector3.zero;
                for (int k = 0; k <= posts; k++)
                {
                    Vector3 p = Vector3.Lerp(a, c, k / (float)posts);
                    p.y = terrain.Height(p.x, p.z);
                    if (p.y < 0.5f || terrain.IsNearTrack(p.x, p.z, 2f)) { prev = Vector3.zero; continue; }
                    f.Box(p + Vector3.up * 0.55f, new Vector3(0.18f, 1.1f, 0.18f), Quaternion.identity, 0);
                    if (prev != Vector3.zero)
                    {
                        f.Beam(prev + Vector3.up * 0.95f, p + Vector3.up * 0.95f, 0.12f, 1);
                        f.Beam(prev + Vector3.up * 0.5f, p + Vector3.up * 0.5f, 0.1f, 1);
                    }
                    prev = p;
                }
            }
            Put(parent, "Fences", MK.Store(f.ToMesh("NUM_Fences"), "NUM_Fences"), new[] { pal.woodDark, pal.wood });
        }

        // ------------------------------------------------------------------ pack coasters in the background

        static void BuildBackgroundCoasters(Transform parent, NumTerrainFunction terrain, NumMaterialLibraryBuilder.Palette pal)
        {
            var placements = new[]
            {
                (NumEditorPaths.HillPrefab, new Vector3(-118f, 0f, 70f), 35f),
                (NumEditorPaths.HelixPrefab, new Vector3(118f, 0f, 60f), -20f)
            };
            foreach (var (p, pos, yaw) in placements)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (prefab == null) { Debug.LogWarning("[Non-Uniform Motion] missing generated prefab " + p + " (run step 1 Import)"); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                float y = terrain.Height(pos.x, pos.z);
                go.transform.SetPositionAndRotation(new Vector3(pos.x, Mathf.Max(0f, y) + 0.2f, pos.z), Quaternion.Euler(0f, yaw, 0f));
                go.transform.localScale = Vector3.one * 1.4f;
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // simple dark supports under the background ride so it does not float
                var b = new MK.Builder();
                var bounds = new Bounds(go.transform.position, Vector3.zero);
                var temp = new List<MeshCollider>();
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) { bounds.Encapsulate(r.bounds); var mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) { var mc = r.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; temp.Add(mc); } }
                Physics.SyncTransforms();
                for (float x = bounds.min.x; x <= bounds.max.x; x += 7f)
                    for (float z = bounds.min.z; z <= bounds.max.z; z += 7f)
                    {
                        if (!Physics.Raycast(new Vector3(x, bounds.max.y + 5f, z), Vector3.down, out var hit, 60f)) continue;
                        float g = terrain.Height(x, z);
                        if (hit.point.y - g > 1f) b.Beam(new Vector3(x, g, z), hit.point, 0.25f, 0);
                    }
                foreach (var mc in temp) Object.DestroyImmediate(mc);
                Put(parent, go.name + "_Supports", MK.Store(b.ToMesh("NUM_BgSupports_" + go.name), "NUM_BgSupports_" + go.name), new[] { pal.support });
            }
        }
    }
}