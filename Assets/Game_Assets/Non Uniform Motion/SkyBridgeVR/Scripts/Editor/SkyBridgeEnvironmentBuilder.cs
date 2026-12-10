using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using P = TeachingAndLearning.NonUniformMotionVR.EditorTools.SkyBridgePrefabFactory;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// A bright sky world of themed floating islands, dressed with the curated HQP low-poly models (trees, flowers,
    /// mushrooms, rocks, stone-circle stones, clouds) and procedural pieces (islands, crystals, windmill, balloon,
    /// birds, waterfalls). Start: Meadow Landing. Goal (moved to the level's total distance at runtime): Portal Ruins.
    /// Around them: Autumn Grove, Pine Peak, Crystal Isle, Windmill Farm, Tropical Lagoon, Mushroom Isle and a Stone
    /// Circle, with a drifting hot-air balloon, circling birds, bobbing rocks and a cloud sea below. Scenery never
    /// touches the measured lane (|x| &lt; 2.4 m between the start and the goal).
    /// </summary>
    public static class SkyBridgeEnvironmentBuilder
    {
        public sealed class Result
        {
            public Transform goalIsland;
            public Renderer portalGlow;
            public List<Renderer> accentRenderers = new List<Renderer>();
            public int importedModelsUsed;
        }

        sealed class Kit
        {
            public Mesh cube, sphere, crystal, tree, torus, disc, cylinder;
            public Mesh[] rocks;
            public Material grass, rock, dirt, stone, stoneDark, wood, leaf, trunk, crystalMat, cloud, water, lantern, portal, portalGold, accent,
                            balloonRed, balloonYellow, sail, bird, roof;
        }

        static Kit k;
        static Result res;
        static System.Random rng;

        public static Result Build(Transform env)
        {
            rng = new System.Random(4242);
            res = new Result();
            k = new Kit
            {
                cube = SkyBridgeMeshFactory.Cube(),
                sphere = SkyBridgeMeshFactory.Sphere(),
                cylinder = SkyBridgeMeshFactory.Cylinder(),
                crystal = SkyBridgeMeshFactory.Crystal("SB_Crystal"),
                tree = SkyBridgeMeshFactory.ConeTree("SB_ConeTree"),
                torus = SkyBridgeMeshFactory.Torus("SB_PortalRing", 1.45f, 0.14f),
                disc = SkyBridgeMeshFactory.Disc("SB_PortalDisc", 1.34f),
                rocks = new[] { SkyBridgeMeshFactory.Rock("SB_Rock1", 3), SkyBridgeMeshFactory.Rock("SB_Rock2", 8), SkyBridgeMeshFactory.Rock("SB_Rock3", 21) },
                grass = SkyBridgeMaterialFactory.Lit("SB_Grass", new Color(0.4f, 0.72f, 0.3f), 0.1f),
                rock = SkyBridgeMaterialFactory.Lit("SB_Rock", new Color(0.5f, 0.43f, 0.37f), 0.08f),
                dirt = SkyBridgeMaterialFactory.Lit("SB_Dirt", new Color(0.45f, 0.33f, 0.22f), 0.05f),
                stone = SkyBridgeMaterialFactory.Lit("SB_Stone", new Color(0.82f, 0.78f, 0.7f), 0.2f),
                stoneDark = SkyBridgeMaterialFactory.Lit("SB_StoneDark", new Color(0.58f, 0.55f, 0.52f), 0.2f),
                wood = SkyBridgeMaterialFactory.Lit("SB_Wood", new Color(0.52f, 0.34f, 0.2f), 0.15f),
                leaf = SkyBridgeMaterialFactory.Lit("SB_Leaf", new Color(0.24f, 0.6f, 0.3f), 0.1f),
                trunk = SkyBridgeMaterialFactory.Lit("SB_Trunk", new Color(0.45f, 0.3f, 0.18f), 0.1f),
                crystalMat = SkyBridgeMaterialFactory.Lit("SB_Crystal", new Color(0.4f, 0.9f, 1f), 0.8f, new Color(0.2f, 0.7f, 0.9f) * 1.6f),
                cloud = SkyBridgeMaterialFactory.Lit("SB_Cloud", new Color(0.97f, 0.98f, 1f), 0.05f, new Color(0.35f, 0.38f, 0.42f)),
                water = SkyBridgeMaterialFactory.Transparent("SB_Water", new Color(0.45f, 0.8f, 1f, 0.65f), new Color(0.15f, 0.4f, 0.6f)),
                lantern = SkyBridgeMaterialFactory.Lit("SB_LanternGlow", new Color(1f, 0.85f, 0.5f), 0.4f, new Color(1f, 0.72f, 0.3f) * 2.5f),
                portal = SkyBridgeMaterialFactory.Transparent("SB_PortalGlow", new Color(0.6f, 0.4f, 1f, 0.55f), new Color(0.55f, 0.35f, 1f) * 2.5f),
                portalGold = SkyBridgeMaterialFactory.Lit("SB_PortalGold", new Color(1f, 0.8f, 0.35f), 0.7f, new Color(1f, 0.7f, 0.25f) * 1.2f, 0.6f),
                accent = SkyBridgeMaterialFactory.Lit("SB_Accent", new Color(0.25f, 0.85f, 1f), 0.5f, new Color(0.25f, 0.85f, 1f) * 2f),
                balloonRed = SkyBridgeMaterialFactory.Lit("SB_BalloonRed", new Color(0.9f, 0.25f, 0.22f), 0.3f),
                balloonYellow = SkyBridgeMaterialFactory.Lit("SB_BalloonYellow", new Color(1f, 0.82f, 0.25f), 0.3f),
                sail = SkyBridgeMaterialFactory.Lit("SB_Sail", new Color(0.95f, 0.93f, 0.86f), 0.1f),
                bird = SkyBridgeMaterialFactory.Lit("SB_Bird", new Color(0.18f, 0.2f, 0.26f), 0.1f),
                roof = SkyBridgeMaterialFactory.Lit("SB_Roof", new Color(0.72f, 0.28f, 0.2f), 0.15f),
            };

            Lighting(env);
            StartIsland(env);
            GoalIsland(env);

            var backdrop = Group("FloatingIslandBackdrop", env, Vector3.zero);
            AutumnGrove(Island(backdrop, "AutumnGrove", new Vector3(-17f, -4f, 9f), 6f, 1.5f, 10));
            PinePeak(Island(backdrop, "PinePeak", new Vector3(21f, 3f, 20f), 5f, 2.4f, 11));
            CrystalIsle(Island(backdrop, "CrystalIsle", new Vector3(-23f, 6f, 33f), 4.5f, 1.6f, 12));
            WindmillFarm(Island(backdrop, "WindmillFarm", new Vector3(24f, -6f, 44f), 6.5f, 1.3f, 13));
            TropicalLagoon(Island(backdrop, "TropicalLagoon", new Vector3(-19f, -9f, 56f), 7f, 1.3f, 14));
            MushroomIsle(Island(backdrop, "MushroomIsle", new Vector3(18f, 5f, 67f), 5f, 1.6f, 15));
            StoneCircle(Island(backdrop, "StoneCircle", new Vector3(-30f, 1f, 76f), 6f, 1.4f, 16));
            AutumnGrove(Island(backdrop, "OakHill", new Vector3(15f, -3f, -12f), 4.5f, 1.5f, 17), oak: true);
            TropicalLagoon(Island(backdrop, "FallsIsland", new Vector3(-21f, -2f, -9f), 5.5f, 1.4f, 18));
            PinePeak(Island(backdrop, "FarPines", new Vector3(36f, 9f, 90f), 8f, 1.6f, 19));
            CrystalIsle(Island(backdrop, "FarCrystals", new Vector3(-40f, 12f, 100f), 7f, 1.6f, 20));
            FloatingRocks(env);
            SkyLife(env);
            Clouds(env);
            return res;
        }

        // ------------------------------------------------------------------ helpers

        static Transform Group(string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go.transform;
        }

        static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        /// <summary>A floating island (grass top + rock body) with a few small rocks hanging underneath; returns its top.</summary>
        static Transform Island(Transform parent, string name, Vector3 pos, float radius, float depthFactor, int seed, float stretch = 1f)
        {
            var g = Group(name, parent, pos);
            g.localRotation = Quaternion.Euler(0f, seed * 37f % 360f, 0f);
            P.MeshObject("Rock", g, SkyBridgeMeshFactory.Island("SB_Island_" + name, radius, radius * depthFactor, 300 + seed, stretch), new[] { k.grass, k.rock }, Vector3.zero, Vector3.one);
            for (int i = 0; i < 3; i++)
            {
                float a = R(0f, 6.28f);
                var chunk = P.MeshObject("HangingRock", g, k.rocks[i % 3], k.rock,
                    new Vector3(Mathf.Cos(a) * radius * 0.5f, -radius * depthFactor - R(1f, 3f), Mathf.Sin(a) * radius * 0.5f), Vector3.one * R(0.5f, 1.2f), false);
                var m = chunk.AddComponent<SkyBridgeAmbientMotion>();
                m.mode = SkyBridgeAmbientMotion.Mode.Bob; m.amount = R(0.2f, 0.5f);
            }
            return g;
        }

        /// <summary>Places an HQP model (or a procedural stand-in when the copy is missing).</summary>
        static GameObject Prop(Transform parent, string model, Vector3 pos, float scale, float yaw = -1f, bool shadows = true)
        {
            var prefab = SkyBridgeAssetCatalog.HqpModel(model);
            GameObject go;
            if (prefab != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                res.importedModelsUsed++;
            }
            else
            {
                go = model.Contains("Tree")
                    ? P.MeshObject(model, parent, k.tree, new[] { k.trunk, k.leaf }, Vector3.zero, Vector3.one * 3f)
                    : P.MeshObject(model, parent, k.rocks[0], k.rock, Vector3.zero, Vector3.one * 0.6f);
            }
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw >= 0f ? yaw : R(0f, 360f), 0f);
            go.transform.localScale *= scale;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Random spots on an island top (ring between r0 and r1 of the radius).</summary>
        static Vector3 Spot(float radius, float r0 = 0.15f, float r1 = 0.8f, bool avoidLane = false)
        {
            for (int tries = 0; tries < 20; tries++)
            {
                float a = R(0f, 6.28f), d = radius * R(r0, r1);
                var p = new Vector3(Mathf.Cos(a) * d, 0.02f, Mathf.Sin(a) * d);
                if (!avoidLane || Mathf.Abs(p.x) > 2.4f) return p;
            }
            return new Vector3(radius * 0.6f, 0.02f, 0f);
        }

        static void Scatter(Transform t, float radius, string[] models, int count, float s0, float s1, bool avoidLane = false, bool shadows = false)
        {
            for (int i = 0; i < count; i++) Prop(t, models[rng.Next(models.Length)], Spot(radius, 0.1f, 0.85f, avoidLane), R(s0, s1), -1f, shadows);
        }

        static readonly string[] Flowers = { "Yellow_Flower_1", "Pink_Flower_2", "Light_Purple_Flower_3", "White_Flower_1", "Blue_Flower_1", "Orange_Flower_1" };
        static readonly string[] Bushes = { "Bush_2", "Bush_5", "Bush_9", "Pink_Flower_Bush_3" };
        static readonly string[] Grass = { "Grass_2", "Grass_5", "Plant_4" };
        static readonly string[] SmallRocks = { "Rock_2", "Rock_5", "Small_Rock_3", "Stone_2", "Stone_4" };

        // ------------------------------------------------------------------ lighting

        static void Lighting(Transform env)
        {
            var lighting = Group("Lighting", env, Vector3.zero);
            var sun = new GameObject("Sun", typeof(Light));
            sun.transform.SetParent(lighting, false);
            sun.transform.rotation = Quaternion.Euler(38f, -40f, 0f);
            var l = sun.GetComponent<Light>();
            l.type = LightType.Directional;
            l.color = new Color(1f, 0.94f, 0.84f);
            l.intensity = 1.3f;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.65f;
            RenderSettings.sun = l;
            RenderSettings.skybox = SkyBridgeMaterialFactory.Skybox();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.78f, 0.96f);
            RenderSettings.ambientEquatorColor = new Color(0.7f, 0.72f, 0.8f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.46f, 0.52f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.76f, 0.86f, 0.97f);
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 280f;
        }

        // ------------------------------------------------------------------ start and goal

        static void StartIsland(Transform env)
        {
            var start = Group("StartIsland", env, Vector3.zero);
            P.MeshObject("Island", start, SkyBridgeMeshFactory.Island("SB_IslandStart", 6f, 8f, 11, 1.1f), new[] { k.grass, k.rock }, new Vector3(0f, -0.28f, -5f), Vector3.one);
            // a wooden landing deck that ends exactly at the start line (x = 0)
            P.MeshObject("LandingDeck", start, k.cube, k.wood, new Vector3(0f, -0.1f, -2.25f), new Vector3(3.2f, 0.2f, 4.5f));
            P.MeshObject("StartLine", start, k.cube, k.portalGold, new Vector3(0f, 0.005f, -0.04f), new Vector3(2.2f, 0.02f, 0.08f), false);
            foreach (var x in new[] { -1.75f, 1.75f }) { Lantern(start, new Vector3(x, 0f, -0.4f)); Lantern(start, new Vector3(x, 0f, -4.1f)); }
            Signpost(start, new Vector3(-2.7f, 0f, -0.9f), "START\n0 m");
            var meadow = Group("Meadow", start, new Vector3(0f, -0.26f, -5f));
            foreach (var p in new[] { new Vector3(-4f, 0f, 1.5f), new Vector3(4.2f, 0f, 0.5f), new Vector3(3.5f, 0f, -3f), new Vector3(-3.8f, 0f, -2.8f) })
                Prop(meadow, p.x < 0 ? "Oak_Tree_1" : "Oak_Tree_5", p, R(0.8f, 1f));
            for (int i = 0; i < 14; i++) Prop(meadow, Flowers[i % Flowers.Length], Spot(5f, 0.2f, 0.85f, true), R(1.2f, 1.8f), -1f, false);
            Scatter(meadow, 5f, Bushes, 5, 1f, 1.4f, true, true);
            Scatter(meadow, 5f, Grass, 10, 1f, 1.5f, true);
            Prop(meadow, "Firewood_3", new Vector3(3.2f, 0f, 2.6f), 1f);
            Prop(meadow, "Brown_Mushroom_4", new Vector3(-3.1f, 0f, 2.4f), 3f, -1f, false);
        }

        static void GoalIsland(Transform env)
        {
            var goal = Group("GoalIsland", env, new Vector3(0f, 0f, 20f));
            res.goalIsland = goal;
            P.MeshObject("Island", goal, SkyBridgeMeshFactory.Island("SB_IslandGoal", 7f, 9f, 23, 1.1f), new[] { k.grass, k.rock }, new Vector3(0f, -0.28f, 5.2f), Vector3.one);
            P.MeshObject("GoalPlaza", goal, k.cube, k.stoneDark, new Vector3(0f, -0.13f, 2.6f), new Vector3(3.4f, 0.25f, 5.2f));
            var finish = P.MeshObject("FinishLine", goal, k.cube, k.accent, new Vector3(0f, 0.005f, 0.04f), new Vector3(2.2f, 0.02f, 0.08f), false);
            res.accentRenderers.Add(finish.GetComponent<Renderer>());
            // well past the finish line, so panels shown at the goal stand in front of it
            var portal = Group("Portal", goal, new Vector3(0f, 0f, 4.6f));
            P.MeshObject("Ring", portal, k.torus, k.portalGold, new Vector3(0f, 1.6f, 0f), Vector3.one);
            var glow = P.MeshObject("Glow", portal, k.disc, k.portal, new Vector3(0f, 1.6f, 0.02f), Vector3.one, false);
            res.portalGlow = glow.GetComponent<Renderer>();
            res.portalGlow.enabled = false;
            var spin = P.MeshObject("OrbitCrystal", portal, k.crystal, k.crystalMat, new Vector3(0f, 1.6f, 0f), Vector3.one * 0.35f, false);
            var orbit = spin.AddComponent<SkyBridgeAmbientMotion>(); orbit.mode = SkyBridgeAmbientMotion.Mode.Orbit; orbit.amount = 1.9f; orbit.speed = 40f;
            res.accentRenderers.Add(spin.GetComponent<Renderer>());
            P.Label("PortalSign", portal, new Vector3(0f, 3.5f, 0f), 1.1f, "PORTAL OF MOTION", new Color(1f, 0.85f, 0.4f));
            // ancient stone circle around the portal, kept clear of the lane
            var ruins = Group("Ruins", goal, new Vector3(0f, -0.26f, 5.2f));
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Deg2Rad * (20f + i * 23f);
                foreach (var side in new[] { -1f, 1f })
                {
                    if (i % 2 == 1 && side > 0) continue;
                    var p = new Vector3(side * Mathf.Cos(a) * 5.2f, 0f, Mathf.Sin(a) * 4.5f - 1f);
                    if (Mathf.Abs(p.x) < 2.6f) p.x = side * 2.8f;
                    var s = Prop(ruins, i % 2 == 0 ? "Stonehenge_Rock_3" : "Stonehenge_Rock_5", p, 0.45f, Mathf.Rad2Deg * a * side);
                    s.name = "RuinStone";
                }
            }
            foreach (var x in new[] { -1.9f, 1.9f }) Lantern(goal, new Vector3(x, 0f, 0.4f));
            for (int i = 0; i < 6; i++)
            {
                var c = P.MeshObject("Crystal", ruins, k.crystal, k.crystalMat, Spot(6f, 0.55f, 0.85f, true), Vector3.one * R(0.7f, 1.4f), false);
                c.transform.localRotation = Quaternion.Euler(R(-12f, 12f), R(0f, 360f), R(-12f, 12f));
            }
            Scatter(ruins, 6f, new[] { "Blue_Mushroom_2", "Purple_Mushroom_3" }, 8, 2.5f, 4f, true);
            Scatter(ruins, 6f, new[] { "Fir_Tree_3", "Fir_Tree_7" }, 4, 0.7f, 0.9f, true, true);
            Scatter(ruins, 6f, Flowers, 8, 1.2f, 1.6f, true);
        }

        // ------------------------------------------------------------------ themed islands

        static void AutumnGrove(Transform t, bool oak = false)
        {
            string[] trees = oak ? new[] { "Oak_Tree_3", "Oak_Tree_8", "Green_Birch_Tree_4" } : new[] { "Autumn_Birch_Tree_2", "Autumn_Red_Birch_Tree_3", "Oak_Tree_8" };
            Scatter(t, 5f, trees, 6, 0.8f, 1.1f, false, true);
            Scatter(t, 5f, Flowers, 8, 1.3f, 2f);
            Scatter(t, 5f, Bushes, 3, 1f, 1.5f);
            Prop(t, "Oak_Log_2", Spot(5f), 1f);
        }

        static void PinePeak(Transform t)
        {
            Scatter(t, 4.5f, new[] { "Fir_Tree_3", "Fir_Tree_7", "Fir_Tree_7" }, 8, 0.7f, 1.1f, false, true);
            Scatter(t, 4.5f, SmallRocks, 5, 0.8f, 1.4f, false, true);
            Scatter(t, 4.5f, Grass, 6, 1f, 1.6f);
        }

        static void CrystalIsle(Transform t)
        {
            for (int i = 0; i < 9; i++)
            {
                var c = P.MeshObject("Crystal", t, k.crystal, k.crystalMat, Spot(4f, 0f, 0.7f), Vector3.one * R(1f, 2.8f), false);
                c.transform.localRotation = Quaternion.Euler(R(-20f, 20f), R(0f, 360f), R(-20f, 20f));
            }
            var floatCrystal = P.MeshObject("FloatingCrystal", t, k.crystal, k.crystalMat, new Vector3(0f, 5f, 0f), Vector3.one * 2.2f, false);
            var bob = floatCrystal.AddComponent<SkyBridgeAmbientMotion>(); bob.mode = SkyBridgeAmbientMotion.Mode.Bob; bob.amount = 0.6f;
            Scatter(t, 4f, SmallRocks, 4, 0.6f, 1f);
        }

        static void WindmillFarm(Transform t)
        {
            var mill = Group("Windmill", t, new Vector3(-1f, 0f, 0.5f));
            P.MeshObject("Tower", mill, k.cylinder, k.sail, new Vector3(0f, 2.5f, 0f), new Vector3(2f, 2.5f, 2f));
            P.MeshObject("Roof", mill, k.cylinder, k.roof, new Vector3(0f, 5.3f, 0f), new Vector3(2.3f, 0.3f, 2.3f));
            P.MeshObject("Cap", mill, k.sphere, k.roof, new Vector3(0f, 5.6f, 0f), new Vector3(2.1f, 1.4f, 2.1f));
            var hub = Group("Hub", mill, new Vector3(0f, 4.6f, -1.15f));
            hub.localRotation = Quaternion.identity;
            var spin = hub.gameObject.AddComponent<SkyBridgeAmbientMotion>(); spin.mode = SkyBridgeAmbientMotion.Mode.Spin; spin.speed = 35f;
            P.MeshObject("Axle", hub, k.cylinder, k.wood, Vector3.zero, new Vector3(0.25f, 0.2f, 0.25f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < 4; i++)
            {
                var arm = Group("Blade" + i, hub, Vector3.zero);
                arm.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
                P.MeshObject("Spar", arm, k.cube, k.wood, new Vector3(0f, 1.6f, -0.05f), new Vector3(0.12f, 3.2f, 0.08f));
                P.MeshObject("Sail", arm, k.cube, k.sail, new Vector3(0.32f, 1.9f, -0.05f), new Vector3(0.55f, 2.4f, 0.03f));
            }
            Scatter(t, 6f, Flowers, 14, 1.3f, 2f);
            Scatter(t, 6f, Bushes, 4, 1f, 1.4f, false, true);
            Scatter(t, 6f, new[] { "Oak_Tree_1", "Green_Birch_Tree_4" }, 3, 0.8f, 1f, false, true);
            Prop(t, "Firewood_3", Spot(6f), 1.2f);
        }

        static void TropicalLagoon(Transform t)
        {
            var pond = P.MeshObject("Pond", t, k.cylinder, k.water, new Vector3(0.8f, 0.03f, 0f), new Vector3(3.2f, 0.02f, 3.2f), false);
            pond.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Prop(t, "Reed_2", new Vector3(2.4f, 0f, 0.8f), 1.5f, -1f, false);
            Prop(t, "Reed_2", new Vector3(-0.6f, 0f, -1.2f), 1.3f, -1f, false);
            Scatter(t, 6f, new[] { "Palm_Tree_3", "Palm_Tree_7" }, 5, 0.8f, 1.1f, false, true);
            Scatter(t, 6f, new[] { "Pink_Flower_Bush_3", "Orange_Flower_1" }, 6, 1.2f, 1.8f);
            // the pond spills over the edge as a waterfall
            var fall = P.MeshObject("Waterfall", t, k.cube, k.water, new Vector3(5.6f, -4.5f, 0f), new Vector3(0.15f, 9f, 1.4f), false);
            fall.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            P.MeshObject("Stream", t, k.cube, k.water, new Vector3(3.6f, 0.03f, 0f), new Vector3(4f, 0.02f, 1.2f), false);
        }

        static void MushroomIsle(Transform t)
        {
            // giant glowing mushrooms: the small HQP mushrooms scaled up
            Prop(t, "Blue_Mushroom_2", new Vector3(0f, 0f, 0f), 16f);
            Prop(t, "Purple_Mushroom_3", new Vector3(2.2f, 0f, 1.5f), 11f);
            Prop(t, "Brown_Mushroom_4", new Vector3(-2.3f, 0f, -1f), 9f);
            Scatter(t, 4.5f, new[] { "Blue_Mushroom_2", "Purple_Mushroom_3", "Brown_Mushroom_4" }, 10, 2.5f, 5f);
            for (int i = 0; i < 5; i++)
            {
                var glow = P.MeshObject("Spore", t, k.sphere, k.crystalMat, Spot(4.5f, 0f, 0.8f) + Vector3.up * R(1f, 4f), Vector3.one * 0.18f, false);
                var m = glow.AddComponent<SkyBridgeAmbientMotion>(); m.mode = SkyBridgeAmbientMotion.Mode.Bob; m.amount = 0.5f;
            }
        }

        static void StoneCircle(Transform t)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                Prop(t, i % 2 == 0 ? "Stonehenge_Rock_1" : "Stonehenge_Rock_3", new Vector3(Mathf.Cos(a) * 3.6f, 0f, Mathf.Sin(a) * 3.6f), 0.5f, -Mathf.Rad2Deg * a + 90f);
            }
            P.MeshObject("AltarCrystal", t, k.crystal, k.crystalMat, new Vector3(0f, 0.2f, 0f), Vector3.one * 1.6f, false);
            Scatter(t, 5.5f, Grass, 10, 1f, 1.6f);
            Scatter(t, 5.5f, new[] { "Fir_Tree_7", "Fir_Tree_3" }, 3, 0.8f, 1f, false, true);
        }

        // ------------------------------------------------------------------ props

        static void Lantern(Transform parent, Vector3 pos)
        {
            var g = Group("Lantern", parent, pos);
            P.MeshObject("Post", g, k.cube, k.wood, new Vector3(0f, 0.6f, 0f), new Vector3(0.1f, 1.2f, 0.1f));
            P.MeshObject("Arm", g, k.cube, k.wood, new Vector3(0f, 1.18f, 0f), new Vector3(0.36f, 0.06f, 0.06f));
            P.MeshObject("Light", g, k.sphere, k.lantern, new Vector3(0f, 1.32f, 0f), Vector3.one * 0.2f, false);
        }

        static void Signpost(Transform parent, Vector3 pos, string text)
        {
            var g = Group("Signpost", parent, pos);
            g.localRotation = Quaternion.Euler(0f, 20f, 0f);
            P.MeshObject("Post", g, k.cube, k.wood, new Vector3(0f, 0.75f, 0f), new Vector3(0.12f, 1.5f, 0.12f));
            P.MeshObject("Board", g, k.cube, k.wood, new Vector3(0f, 1.35f, -0.02f), new Vector3(1.1f, 0.5f, 0.06f));
            P.Label("Text", g, new Vector3(0f, 1.35f, -0.06f), 0.6f, text, new Color(1f, 0.92f, 0.7f));
        }

        static void FloatingRocks(Transform env)
        {
            var g = Group("FloatingRocks", env, Vector3.zero);
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var p = new Vector3(side * R(6f, 12f), R(-9f, -3f), R(-6f, 70f));
                var r = P.MeshObject("FloatingRock", g, k.rocks[i % 3], k.rock, p, Vector3.one * R(0.6f, 1.6f), false);
                r.transform.localRotation = Quaternion.Euler(R(0f, 360f), R(0f, 360f), R(0f, 360f));
                var m = r.AddComponent<SkyBridgeAmbientMotion>(); m.mode = SkyBridgeAmbientMotion.Mode.Bob; m.amount = R(0.3f, 0.8f);
                if (i % 3 == 0) Prop(r.transform, "Grass_5", new Vector3(0f, 0.5f, 0f), 0.6f, -1f, false);
            }
        }

        /// <summary>A hot-air balloon drifting in a wide circle and two flocks of birds.</summary>
        static void SkyLife(Transform env)
        {
            var life = Group("SkyLife", env, Vector3.zero);
            var balloonPath = Group("BalloonPath", life, new Vector3(0f, 16f, 34f));
            var balloon = Group("HotAirBalloon", balloonPath, Vector3.zero);
            var drift = balloon.gameObject.AddComponent<SkyBridgeAmbientMotion>(); drift.mode = SkyBridgeAmbientMotion.Mode.Orbit; drift.amount = 42f; drift.speed = 3f;
            P.MeshObject("Envelope", balloon, k.sphere, k.balloonRed, new Vector3(0f, 3f, 0f), new Vector3(3.6f, 4.2f, 3.6f));
            P.MeshObject("Band", balloon, k.sphere, k.balloonYellow, new Vector3(0f, 3f, 0f), new Vector3(3.7f, 1.1f, 3.7f));
            P.MeshObject("Basket", balloon, k.cube, k.wood, new Vector3(0f, 0f, 0f), new Vector3(0.9f, 0.7f, 0.9f));
            foreach (var c in new[] { new Vector3(-0.4f, 0f, -0.4f), new Vector3(0.4f, 0f, -0.4f), new Vector3(-0.4f, 0f, 0.4f), new Vector3(0.4f, 0f, 0.4f) })
                P.MeshObject("Rope", balloon, k.cube, k.trunk, c + new Vector3(0f, 0.85f, 0f), new Vector3(0.03f, 1.1f, 0.03f), false);

            for (int f = 0; f < 2; f++)
            {
                var flockCentre = Group("Flock" + (f + 1), life, f == 0 ? new Vector3(-8f, 11f, 18f) : new Vector3(12f, 14f, 48f));
                for (int i = 0; i < 5; i++)
                {
                    var bird = Group("Bird", flockCentre, new Vector3(R(-2f, 2f), R(-1f, 1f), R(-2f, 2f)));
                    var o = bird.gameObject.AddComponent<SkyBridgeAmbientMotion>(); o.mode = SkyBridgeAmbientMotion.Mode.Orbit; o.amount = R(14f, 20f); o.speed = (f == 0 ? 1f : -1f) * R(10f, 14f); o.phase = i * 0.35f;
                    P.MeshObject("Body", bird, k.sphere, k.bird, Vector3.zero, new Vector3(0.12f, 0.1f, 0.35f), false);
                    foreach (var side in new[] { -1f, 1f })
                    {
                        var pivot = Group("WingPivot", bird, Vector3.zero);
                        pivot.localRotation = Quaternion.Euler(0f, 0f, side > 0 ? 0f : 180f);
                        var flap = pivot.gameObject.AddComponent<SkyBridgeAmbientMotion>(); flap.mode = SkyBridgeAmbientMotion.Mode.Flap; flap.speed = 9f; flap.amount = 35f; flap.phase = i;
                        P.MeshObject("Wing", pivot, k.cube, k.bird, new Vector3(0.28f, 0f, 0f), new Vector3(0.5f, 0.02f, 0.2f), false);
                    }
                }
            }
        }

        static void Clouds(Transform env)
        {
            var clouds = Group("DistantClouds", env, Vector3.zero);
            // the cloud sea under the bridge: a falling player sinks into it (the fall fades to cloud white there)
            var sea = Group("CloudSea", clouds, new Vector3(0f, -21f, 0f));
            for (float z = -10f; z <= 74f; z += 7f)
                for (int side = -1; side <= 1; side++)
                    CloudModel(sea, new Vector3(side * 9f + R(-2f, 2f), R(0f, 2f), z + R(-2f, 2f)), R(0.9f, 1.3f));
            for (int i = 0; i < 18; i++)
            {
                float x = R(-90f, 90f), z = R(-50f, 140f);
                if (Mathf.Abs(x) < 25f) x = Mathf.Sign(x == 0f ? 1f : x) * (25f + Mathf.Abs(x));
                CloudModel(clouds, new Vector3(x, R(4f, 26f), z), R(0.8f, 1.6f));
            }
            for (int i = 0; i < 16; i++)
                CloudModel(clouds, new Vector3(R(-110f, 110f), R(-38f, -28f), R(-60f, 150f)), R(1.2f, 2f));
        }

        static void CloudModel(Transform parent, Vector3 pos, float scale)
        {
            var c = Prop(parent, "Cloud_01", pos, scale, R(0f, 360f), false);
            c.name = "Cloud";
        }
    }
}
