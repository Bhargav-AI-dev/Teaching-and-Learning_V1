using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using L = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionLayout;
using MF = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionMaterialFactory;
using MK = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionMeshKit;
using UI = TeachingAndLearning.UniformMotionVR.EditorTools.UniformMotionUIKit;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>
    /// Builds the reusable low-poly canyon-lake arena: supplied LowPoly Environment Pack geometry (terrain, canyon
    /// "Mounting" cliffs, trees, bushes, rocks, logs, grass, plants) with new URP material copies, plus primitive water,
    /// wooden decks, fences, towers with flags, crates/barrels and the measured rail with its metre ruler.
    /// </summary>
    public static class UniformMotionEnvironmentBuilder
    {
        public sealed class Rail
        {
            public Transform straightRail, metreRuler, leftEnd;
            public TextMeshPro[] labels;
            public TextMeshPro caption;
            public BoxCollider rulerCollider;
        }

        static readonly List<string> Used = new List<string>();
        public static readonly List<UniformWalkArea> WalkAreas = new List<UniformWalkArea>();
        public static readonly List<BoxCollider> WalkSurfaces = new List<BoxCollider>();
        public static IReadOnlyList<string> UsedSourceAssets => Used;

        static MeshRenderer Box(string name, Transform parent, Material m, Vector3 pos, Vector3 size, Quaternion? rot = null)
        {
            return UI.Place(name, parent, MK.Cube, m, pos, rot ?? Quaternion.identity, size, true, true);
        }

        /// <summary>Instantiates a supplied environment prefab and gives the instance new URP materials (the source prefab
        /// and its legacy materials are not modified).</summary>
        public static GameObject Env(string assetName, Transform parent, Vector3 pos, float yaw, float scale, Material overrideMaterial = null)
        {
            string path = UniformMotionSourceAssetCatalog.EnvironmentPrefab(assetName);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Uniform Motion VR] Missing supplied asset " + path); return null; }
            if (!Used.Contains(path)) Used.Add(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = assetName;
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.localRotation;
            go.transform.localScale = go.transform.localScale * scale;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var src = r.sharedMaterials;
                var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++) dst[i] = overrideMaterial != null ? overrideMaterial : MF.EnvironmentCopy(src[i]);
                r.sharedMaterials = dst;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        public static void BuildArena(Transform arena, out Transform[] propLayouts)
        {
            Used.Clear();
            WalkAreas.Clear();
            WalkSurfaces.Clear();
            var p = MF.Materials();
            var deck = Group(arena, "PlayDeck");
            var terrain = Group(arena, "Terrain");
            var canyon = Group(arena, "CanyonBackdrop");
            var water = Group(arena, "Water");
            var mountains = Group(arena, "Mountains");
            var trees = Group(arena, "TreesBushesPlants");
            var rocks = Group(arena, "RocksLogsGrass");
            var platforms = Group(arena, "WoodenPlatforms");

            // ---- player deck (fixed overlook) with planks, front fence and side rails
            for (int i = 0; i < 17; i++)
            {
                float z = -2.55f + i * 0.3f;
                Box("Plank_" + i, deck, i % 2 == 0 ? p.plankA : p.plankB, new Vector3(0f, -0.07f, z), new Vector3(7.4f, 0.12f, 0.28f));
            }
            Box("DeckBeamFront", deck, p.woodDark, new Vector3(0f, -0.2f, 2.3f), new Vector3(7.6f, 0.22f, 0.2f));
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 2; k++)
                    UI.Place("DeckPile_" + i + k, deck, MK.Cylinder, p.woodDark, new Vector3(-3.5f + i * 2.33f, -1.2f, k == 0 ? -2.4f : 2.25f), Quaternion.identity, new Vector3(0.24f, 1.1f, 0.24f), true, true);
            Fence(deck, p, new Vector3(-3.6f, 0f, 2.15f), new Vector3(-0.75f, 0f, 2.15f), "FenceFrontLeft");
            Fence(deck, p, new Vector3(0.75f, 0f, 2.15f), new Vector3(3.6f, 0f, 2.15f), "FenceFrontRight");
            Box("FenceFrontLow", deck, p.wood, new Vector3(0f, 0.42f, 2.15f), new Vector3(1.5f, 0.08f, 0.08f));
            Fence(deck, p, new Vector3(-3.6f, 0f, -2.5f), new Vector3(-3.6f, 0f, 0.75f), "FenceLeft");
            Fence(deck, p, new Vector3(3.6f, 0f, -2.5f), new Vector3(3.6f, 0f, 0.75f), "FenceRight");
            Walk(deck, "DeckWalkSurface", new Vector3(0f, 0f, -0.2f), new Vector2(3.45f, 2.25f), 0f);

            // ---- prop arrangements (one visible per variant: a visible layout change after a failure)
            propLayouts = new Transform[3];
            for (int k = 0; k < 3; k++) propLayouts[k] = Group(platforms, "PropLayout_" + k);
            Crates(propLayouts[0], p, new Vector3(-2.9f, 0f, 1.3f), 2);
            Barrel(propLayouts[0], p, new Vector3(2.9f, 0f, 1.5f));
            Barrel(propLayouts[0], p, new Vector3(3.05f, 0f, 0.9f));
            Crates(propLayouts[1], p, new Vector3(2.85f, 0f, 1.2f), 3);
            Barrel(propLayouts[1], p, new Vector3(-2.95f, 0f, 1.5f));
            Crates(propLayouts[2], p, new Vector3(-2.95f, 0f, 0.4f), 1);
            Crates(propLayouts[2], p, new Vector3(2.95f, 0f, 0.5f), 2);
            Barrel(propLayouts[2], p, new Vector3(-2.9f, 0f, 1.6f));
            for (int k = 1; k < 3; k++) propLayouts[k].gameObject.SetActive(false);

            // ---- piers and decorative watchtowers with red flags (as in the reference)
            // boardwalks around the lake: the player can walk or teleport here and see the range from every side
            Pier(platforms, p, new Vector3(-9.5f, 0f, 3f), new Vector3(-3.4f, 0f, 1.45f), "PierLeft");
            Pier(platforms, p, new Vector3(3.4f, 0f, 1.45f), new Vector3(9.8f, 0f, 3.5f), "PierRight");
            Pier(platforms, p, new Vector3(-9.5f, 0f, 3f), new Vector3(-11f, 0f, 13.2f), "BoardwalkLeft");
            Pier(platforms, p, new Vector3(9.8f, 0f, 3.5f), new Vector3(12f, 0f, 16.3f), "BoardwalkRight");
            Tower(platforms, p, new Vector3(-11.5f, L.WaterY, 15f), 4.2f, "WatchTowerLeft");
            Tower(platforms, p, new Vector3(12.5f, L.WaterY, 18f), 4.8f, "WatchTowerRight");

            // ---- water
            var w = UI.Place("Lake", water, MK.QuadMesh, p.water, new Vector3(0f, L.WaterY, 60f), Quaternion.Euler(90f, 0f, 0f), new Vector3(420f, 420f, 1f), false, true);
            w.receiveShadows = true;

            // ---- terrain behind and around the deck (supplied Terrain / Environment slabs)
            Env("Terrain_1", terrain, new Vector3(0f, -2.3f, -13.5f), 0f, 1.6f);
            Env("Terrain_2", terrain, new Vector3(-26f, -1.6f, -6f), 90f, 1.4f);
            Env("Terrain_2", terrain, new Vector3(26f, -1.6f, -6f), -90f, 1.4f);
            Env("Environment_1", terrain, new Vector3(-17.5f, -1.45f, 11f), 20f, 1.15f);
            Env("Environment_1", terrain, new Vector3(18.5f, -1.45f, 13f), -35f, 1.15f);
            Env("Environment_1", terrain, new Vector3(-4f, -1.75f, 42f), 60f, 1.6f);

            // ---- canyon walls (supplied orange/brown "Mounting" cliffs)
            Env("Mounting_1", canyon, new Vector3(-21f, -1.2f, 22f), 25f, 1.35f);
            Env("Mounting_2", canyon, new Vector3(-27f, -1.4f, 40f), -40f, 1.5f);
            Env("Mounting_3", canyon, new Vector3(-15f, -1.6f, 55f), 15f, 1.3f);
            Env("Mounting_2", canyon, new Vector3(22f, -1.2f, 25f), 70f, 1.3f);
            Env("Mounting_1", canyon, new Vector3(29f, -1.4f, 44f), 150f, 1.6f);
            Env("Mounting_3", canyon, new Vector3(13f, -1.6f, 60f), 190f, 1.4f);
            Env("Mounting_1", canyon, new Vector3(-10.5f, -1.4f, -9f), 80f, 0.85f);
            Env("Mounting_2", canyon, new Vector3(11f, -1.4f, -9.5f), -60f, 0.8f);

            // ---- cool distant mountain silhouettes (same supplied meshes, new cool material)
            float[] mx = { -150f, -95f, -45f, 10f, 60f, 115f, 165f };
            for (int i = 0; i < mx.Length; i++)
                Env(i % 2 == 0 ? "Mounting_2" : "Mounting_1", mountains, new Vector3(mx[i], -3f, 150f + (i % 3) * 22f), i * 47f, 4.2f + (i % 3) * 0.7f, i % 2 == 0 ? p.mountainFar : p.mountainFar2);

            // ---- trees, bushes and plants on the banks
            var rng = new System.Random(7);
            Vector3[] treeSpots =
            {
                new Vector3(-13f, 0.1f, 7f), new Vector3(-15.5f, 0.2f, 12.5f), new Vector3(-19.5f, 0.3f, 9f), new Vector3(-12.5f, 0.25f, 17f), new Vector3(-22f, 0.3f, 15f),
                new Vector3(14f, 0.1f, 8.5f), new Vector3(17f, 0.2f, 14f), new Vector3(21.5f, 0.3f, 10f), new Vector3(15.5f, 0.25f, 20f), new Vector3(23f, 0.3f, 18f),
                new Vector3(-7f, -0.6f, -5.5f), new Vector3(7.5f, -0.6f, -6f), new Vector3(-9.5f, -0.4f, -3f), new Vector3(10f, -0.4f, -2.5f), new Vector3(-3f, 1.6f, 44f), new Vector3(4f, 1.7f, 41f)
            };
            for (int i = 0; i < treeSpots.Length; i++) Env("Tree_" + (1 + i % 3), trees, treeSpots[i], (float)rng.NextDouble() * 360f, 0.42f + (float)rng.NextDouble() * 0.2f);
            Vector3[] bushSpots = { new Vector3(-11.5f, 0.1f, 4.5f), new Vector3(-16f, 0.2f, 6f), new Vector3(12f, 0.1f, 5f), new Vector3(16.5f, 0.2f, 7f), new Vector3(-6.5f, -0.5f, -3.5f), new Vector3(6.5f, -0.5f, -3.8f), new Vector3(-13.5f, 0.2f, 21f), new Vector3(14f, 0.2f, 23f) };
            for (int i = 0; i < bushSpots.Length; i++) Env("Bush_" + (1 + i % 3), trees, bushSpots[i], (float)rng.NextDouble() * 360f, 0.7f + (float)rng.NextDouble() * 0.3f);
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var pos = new Vector3(side * (11f + (float)rng.NextDouble() * 9f), 0.15f, 3f + (float)rng.NextDouble() * 18f);
                Env("Plant_" + (1 + i % 7), trees, pos, (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.5f);
            }

            // ---- rocks in the water, logs and grass (kept clear of the measured lane)
            Env("Rock_2", rocks, new Vector3(-9f, L.WaterY - 0.7f, 6f), 30f, 0.55f);
            Env("Rock_3", rocks, new Vector3(9.5f, L.WaterY - 0.8f, 8f), 120f, 0.5f);
            Env("Rock_5", rocks, new Vector3(-10.5f, L.WaterY - 0.3f, 19f), 200f, 0.8f);
            Env("Rock_4", rocks, new Vector3(10.5f, L.WaterY - 0.3f, 23f), 60f, 0.9f);
            Env("Rock_6", rocks, new Vector3(-6f, L.WaterY - 1.5f, 27f), 10f, 0.7f);
            Env("Rock_1", rocks, new Vector3(5.5f, L.WaterY - 0.12f, 25f), 0f, 0.8f);
            Env("Rock_2", rocks, new Vector3(-5.5f, L.WaterY - 0.9f, 4.2f), 75f, 0.35f);
            Env("Rock_3", rocks, new Vector3(6f, L.WaterY - 0.95f, 4.5f), 15f, 0.32f);
            Env("Stone_1", rocks, new Vector3(-3.1f, 0f, -1.9f), 0f, 1.2f);
            Env("Log_1", rocks, new Vector3(-12.5f, 0.25f, 9.5f), 70f, 0.35f);
            Env("Log_2", rocks, new Vector3(13.5f, 0.25f, 11f), -30f, 0.22f);
            Env("Log_3", rocks, new Vector3(3.1f, 0f, -2.0f), 90f, 0.35f);
            for (int i = 0; i < 12; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Env("Grass_" + (1 + i % 2), rocks, new Vector3(side * (10.5f + (float)rng.NextDouble() * 6f), 0.15f, 3.5f + (float)rng.NextDouble() * 14f), (float)rng.NextDouble() * 360f, 1.4f);
            }
        }

        static Transform Group(Transform parent, string name) { return UI.Node(name, parent, Vector3.zero).transform; }

        static void Fence(Transform parent, MF.Palette p, Vector3 a, Vector3 b, string name)
        {
            var root = UI.Node(name, parent, Vector3.zero).transform;
            Vector3 d = b - a;
            float len = d.magnitude;
            int posts = Mathf.Max(2, Mathf.CeilToInt(len / 1.2f) + 1);
            for (int i = 0; i < posts; i++)
                Box("Post_" + i, root, p.woodDark, Vector3.Lerp(a, b, i / (float)(posts - 1)) + new Vector3(0f, 0.47f, 0f), new Vector3(0.1f, 0.94f, 0.1f));
            var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            Box("RailTop", root, p.wood, (a + b) * 0.5f + new Vector3(0f, 0.88f, 0f), new Vector3(0.09f, 0.08f, len), rot);
            Box("RailMid", root, p.woodLight, (a + b) * 0.5f + new Vector3(0f, 0.48f, 0f), new Vector3(0.07f, 0.07f, len), rot);
        }

        /// <summary>Walkable floor: a walk area for locomotion plus a thin collider the ray can teleport onto.</summary>
        static void Walk(Transform parent, string name, Vector3 center, Vector2 half, float yaw)
        {
            var go = UI.Node(name, parent, Vector3.zero);
            go.transform.SetPositionAndRotation(center + new Vector3(0f, -0.05f, 0f), Quaternion.Euler(0f, yaw, 0f));
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(half.x * 2f, 0.1f, half.y * 2f);
            WalkAreas.Add(new UniformWalkArea(new Vector3(center.x, 0f, center.z), half, yaw));
            WalkSurfaces.Add(col);
        }

        static void Crates(Transform parent, MF.Palette p, Vector3 at, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float s = 0.62f - i * 0.08f;
                var pos = at + new Vector3(i == 1 ? 0.05f : 0f, s * 0.5f + (i > 0 ? 0.62f : 0f) + (i > 1 ? 0.54f : 0f), 0f);
                var c = Box("Crate_" + i, parent, p.crate, pos, Vector3.one * s, Quaternion.Euler(0f, i * 17f, 0f));
                Box("Band", c.transform, p.woodDark, Vector3.zero, new Vector3(1.02f, 0.18f, 1.02f));
                Box("Cross", c.transform, p.woodDark, new Vector3(0f, 0f, -0.505f), new Vector3(0.14f, 1.25f, 0.02f), Quaternion.Euler(0f, 0f, 45f));
            }
        }

        static void Barrel(Transform parent, MF.Palette p, Vector3 at)
        {
            var b = UI.Place("Barrel", parent, MK.Prism(10, 0.27f, 0.82f), p.barrel, at + new Vector3(0f, 0.41f, 0f), Quaternion.identity, Vector3.one, true, true);
            UI.Place("BandTop", b.transform, MK.Prism(10, 0.285f, 0.05f), p.barrelBand, new Vector3(0f, 0.28f, 0f), Quaternion.identity, Vector3.one, true, true);
            UI.Place("BandBottom", b.transform, MK.Prism(10, 0.285f, 0.05f), p.barrelBand, new Vector3(0f, -0.28f, 0f), Quaternion.identity, Vector3.one, true, true);
        }

        static void Pier(Transform parent, MF.Palette p, Vector3 a, Vector3 b, string name)
        {
            var root = UI.Node(name, parent, Vector3.zero).transform;
            Vector3 d = b - a;
            float len = d.magnitude;
            var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            int n = Mathf.CeilToInt(len / 0.32f);
            for (int i = 0; i < n; i++)
                Box("Board_" + i, root, i % 2 == 0 ? p.plankA : p.plankB, a + d * ((i + 0.5f) / n) + new Vector3(0f, -0.08f, 0f), new Vector3(1.4f, 0.1f, len / n * 0.95f), rot);
            Walk(root, "WalkSurface", (a + b) * 0.5f, new Vector2(0.62f, len * 0.5f + 0.35f), Quaternion.LookRotation(d.normalized, Vector3.up).eulerAngles.y);
            for (int i = 0; i <= 3; i++)
            {
                Vector3 q = Vector3.Lerp(a, b, i / 3f);
                Vector3 side = Vector3.Cross(Vector3.up, d.normalized) * 0.65f;
                UI.Place("Pile_" + i + "a", root, MK.Cylinder, p.woodDark, q + side + new Vector3(0f, -0.9f, 0f), Quaternion.identity, new Vector3(0.18f, 0.95f, 0.18f), true, true);
                UI.Place("Pile_" + i + "b", root, MK.Cylinder, p.woodDark, q - side + new Vector3(0f, -0.9f, 0f), Quaternion.identity, new Vector3(0.18f, 0.95f, 0.18f), true, true);
            }
        }

        /// <summary>Low-poly wooden watchtower with a red flag (procedural; none was supplied).</summary>
        public static Transform Tower(Transform parent, MF.Palette p, Vector3 basePos, float height, string name)
        {
            var root = UI.Node(name, parent, basePos).transform;
            float half = 0.75f;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1f : 1f, sz = (i & 2) == 0 ? -1f : 1f;
                Box("Leg_" + i, root, p.woodDark, new Vector3(sx * half, height * 0.5f, sz * half), new Vector3(0.16f, height, 0.16f));
            }
            Box("BraceX", root, p.wood, new Vector3(0f, height * 0.45f, -half), new Vector3(0.08f, height * 0.95f, 0.08f), Quaternion.Euler(0f, 0f, 32f));
            Box("BraceX2", root, p.wood, new Vector3(0f, height * 0.45f, half), new Vector3(0.08f, height * 0.95f, 0.08f), Quaternion.Euler(0f, 0f, -32f));
            Box("Floor", root, p.plankA, new Vector3(0f, height, 0f), new Vector3(2.0f, 0.14f, 2.0f));
            for (int i = 0; i < 4; i++)
            {
                var rot = Quaternion.Euler(0f, i * 90f, 0f);
                Box("Rail_" + i, root, p.wood, new Vector3(0f, height + 0.55f, 0f) + rot * new Vector3(0f, 0f, 0.95f), new Vector3(2.0f, 0.1f, 0.08f), rot);
                Box("Wall_" + i, root, p.woodLight, new Vector3(0f, height + 0.3f, 0f) + rot * new Vector3(0f, 0f, 0.97f), new Vector3(1.9f, 0.42f, 0.05f), rot);
            }
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1f : 1f, sz = (i & 2) == 0 ? -1f : 1f;
                Box("RoofPost_" + i, root, p.woodDark, new Vector3(sx * 0.85f, height + 0.9f, sz * 0.85f), new Vector3(0.1f, 1.8f, 0.1f));
            }
            UI.Place("Roof", root, MK.Prism(4, 1.75f, 0.5f), p.woodDark, new Vector3(0f, height + 1.95f, 0f), Quaternion.Euler(0f, 45f, 0f), Vector3.one, true, true);
            Box("FlagPole", root, p.woodDark, new Vector3(0f, height + 2.8f, 0f), new Vector3(0.06f, 1.4f, 0.06f));
            UI.Place("Flag", root, MK.Flag(0.9f, 0.55f), p.flag, new Vector3(0.03f, height + 3.2f, 0f), Quaternion.identity, Vector3.one, true, true);
            return root;
        }

        /// <summary>The straight measured rail (beam, track, supports, end towers) and the metre ruler (0..12 m).</summary>
        public static Rail BuildRail(Transform lane)
        {
            var p = MF.Materials();
            var rail = new Rail();
            rail.straightRail = UI.Node("StraightRail", lane, new Vector3(0f, 0f, L.RailDepth)).transform;
            rail.metreRuler = UI.Node("MetreRuler", lane, new Vector3(0f, 0f, L.RailDepth)).transform;
            float halfLen = L.RailLength * 0.5f;
            var sr = rail.straightRail;
            Box("Beam", sr, p.wood, new Vector3(0f, L.RailBeamTop - 0.15f, 0.05f), new Vector3(L.RailLength + 1.4f, 0.3f, 0.32f));
            Box("Track", sr, p.metal, new Vector3(0f, L.RailBeamTop + 0.015f, 0.05f), new Vector3(L.RailLength + 1.4f, 0.03f, 0.14f));
            for (int i = 0; i <= 4; i++)
                UI.Place("Support_" + i, sr, MK.Cylinder, p.woodDark, new Vector3(-halfLen - 0.5f + i * (L.RailLength + 1f) / 4f, (L.RailBeamTop - 0.3f + L.WaterY - 0.6f) * 0.5f, 0.1f), Quaternion.identity, new Vector3(0.18f, (L.RailBeamTop - 0.3f - L.WaterY + 0.6f) * 0.5f, 0.18f), true, true);
            Tower(sr, p, new Vector3(-halfLen - 1.45f, L.WaterY, 0.4f), 2.4f, "RailTowerLeft");
            Tower(sr, p, new Vector3(halfLen + 1.45f, L.WaterY, 0.4f), 2.4f, "RailTowerRight");
            rail.leftEnd = UI.Node("RulerZero_Left", sr, new Vector3(-halfLen, L.LaneHeight, 0f)).transform;

            var mr = rail.metreRuler;
            Box("RulerBoard", mr, p.targetWhite, new Vector3(0f, L.RailBeamTop - 0.15f, -0.13f), new Vector3(L.RailLength + 0.6f, 0.26f, 0.03f));
            int ticks = Mathf.RoundToInt(L.RailLength * 2f);
            for (int i = 0; i <= ticks; i++)
            {
                bool major = i % 2 == 0;
                float x = -halfLen + i * 0.5f;
                Box("Tick_" + i, mr, p.black, new Vector3(x, L.RailBeamTop - 0.04f - (major ? 0.04f : 0.02f), -0.15f), new Vector3(major ? 0.025f : 0.015f, major ? 0.1f : 0.06f, 0.01f));
            }
            var labels = new TextMeshPro[Mathf.RoundToInt(L.RailLength) + 1];
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i] = UI.Text(mr, "Label_" + i, i == 0 ? "0 m" : i.ToString(), new Vector3(-halfLen + i, L.RailBeamTop - 0.22f, -0.16f), new Vector2(0.9f, 0.2f), 0.13f, MF.Hex(0x1B1F29), TextAlignmentOptions.Center, FontStyles.Bold);
                labels[i].gameObject.layer = 0;
            }
            rail.labels = labels;
            rail.caption = UI.Text(mr, "DirectionCaption", "+ direction \u2192", new Vector3(halfLen - 1.2f, L.RailBeamTop - 0.42f, -0.16f), new Vector2(3f, 0.2f), 0.12f, Color.white, TextAlignmentOptions.Right, FontStyles.Bold, true);
            rail.caption.gameObject.layer = 0;
            var colGo = UI.Node("RulerPickZone", mr, new Vector3(0f, 1.0f, 0.05f));
            rail.rulerCollider = colGo.AddComponent<BoxCollider>();
            rail.rulerCollider.size = new Vector3(L.RailLength + 0.6f, 1.9f, 0.3f);
            rail.rulerCollider.isTrigger = true;
            return rail;
        }
    }
}