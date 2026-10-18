// SpeedSceneBuilder.Environment: the warehouse room (polished floor with lane lines, walls with big window openings,
// ceiling light panels and skylights, dark-blue racks with orange beams full of boxes and crates (seed 4242), the open
// loading dock and a blue box truck, the ZONE A sign) inside a landscape built ONLY from the user's uploaded pack
// (Assets/Game_Assets/Uniform_Motion/LowPoly Environment Pack - referenced prefab instances, never modified): terrain,
// Environment_1, mountains, trees, rocks, bushes, plants, logs, stones and grass outside, with the pack's skybox.
// Pack materials use the Built-in Standard shader (pink in URP), so URP Lit copies (M_UM_*) are set on the instances.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpeedParcelSort.Editor
{
    public static partial class SpeedSceneBuilder
    {
        public const string PackDir = "Assets/Game_Assets/Uniform_Motion/LowPoly Environment Pack/";
        static readonly Dictionary<Material, Material> urpCopies = new Dictionary<Material, Material>();
        static readonly Dictionary<string, MeshBuilder> envGroups = new Dictionary<string, MeshBuilder>();

        static void BuildLighting(VolumeProfile profile)
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(PackDir + "Demo/Skybox.mat");
            if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = SpeedTheme.Hex(0xCFE3FF);
            RenderSettings.ambientEquatorColor = SpeedTheme.Hex(0xE9EEF5);
            RenderSettings.ambientGroundColor = SpeedTheme.Hex(0xB8C2D0);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = SpeedTheme.Hex(0xDCE8F7);
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 130f;

            var root = GO("Lighting", null, Vector3.zero).transform;
            var sun = GO("Sun", root, new Vector3(0f, 20f, 0f), Quaternion.Euler(52f, -28f, 0f)).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            RenderSettings.sun = sun;
            Vector3[] fills = { new Vector3(-3f, 7.2f, 2.5f), new Vector3(3f, 7.2f, 2.5f), new Vector3(-3f, 7.2f, 9f), new Vector3(3f, 7.2f, 9f), new Vector3(-3f, 7.2f, 16f), new Vector3(3f, 7.2f, 16f) };
            for (int i = 0; i < fills.Length; i++)
            {
                var l = GO("Fill_" + i, root, fills[i]).AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(1f, 0.94f, 0.84f); l.intensity = 2.2f; l.range = 12f; l.shadows = LightShadows.None;
            }
            var vol = GO("PostVolume", root, Vector3.zero).AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 1f; vol.sharedProfile = profile;
            Note("skybox: " + (sky != null ? "pack Skybox.mat" : "not found"));
        }

        static MeshBuilder EB(string matKey)
        {
            MeshBuilder b;
            if (!envGroups.TryGetValue(matKey, out b)) { b = new MeshBuilder(); envGroups[matKey] = b; }
            return b;
        }
        static void EBox(string mat, Vector3 c, Vector3 s) { EB(mat).Box(0, c, s, Quaternion.identity); }

        static Material UrpCopy(Material src)
        {
            if (src == null) return null;
            Material m;
            if (urpCopies.TryGetValue(src, out m) && m != null) return m;
            Color c = src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
            Texture tex = src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;
            float gloss = src.HasProperty("_Glossiness") ? src.GetFloat("_Glossiness") : 0.1f;
            m = SpeedMaterials.Lit("M_UM_" + src.name.Replace(" ", "_"), c, Mathf.Min(gloss, 0.3f), tex);
            urpCopies[src] = m;
            return m;
        }

        static GameObject PlacePack(string prefab, Transform parent, Vector3 pos, float yaw, float scale, bool groundAlign)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PackDir + "Prefabs/" + prefab + ".prefab");
            if (asset == null) { Note("pack prefab missing: " + prefab); return null; }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            g.transform.localScale = Vector3.one * scale;
            var rends = g.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends)
            {
                var sm = r.sharedMaterials;
                for (int i = 0; i < sm.Length; i++) sm[i] = UrpCopy(sm[i]) ?? M("Floor");
                r.sharedMaterials = sm;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (groundAlign && rends.Length > 0)
            {
                var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
                g.transform.position += Vector3.up * (pos.y - b.min.y);
            }
            return g;
        }

        static Bounds BoundsOf(GameObject g)
        {
            var rends = g.GetComponentsInChildren<Renderer>(true);
            var b = rends.Length > 0 ? rends[0].bounds : new Bounds(g.transform.position, Vector3.zero);
            foreach (var r in rends) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Nature only outside the warehouse, and keep the dock approach and truck clear.</summary>
        static bool Blocked(Vector2 p, float pad)
        {
            if (p.x > -13f - pad && p.x < 13f + pad && p.y > -5f - pad && p.y < 23f + pad) return true;
            if (Mathf.Abs(p.x) < 5f + pad && p.y >= 23f && p.y < 33f) return true;
            return false;
        }

        static void Wall(Vector3 from, Vector3 to, float thick, bool windows)
        {
            // a straight wall between two floor points; with windows: low band 0-1.2 m, high band 3.8-9 m, pillars every 4 m
            Vector3 d = to - from; float len = d.magnitude; bool alongZ = Mathf.Abs(d.z) > Mathf.Abs(d.x);
            Vector3 mid = (from + to) * 0.5f;
            System.Func<float, float, Vector3> size = (l, h) => alongZ ? new Vector3(thick, h, l) : new Vector3(l, h, thick);
            if (!windows) { EBox("Wall", mid + Vector3.up * 4.5f, size(len, 9f)); return; }
            EBox("Wall", mid + Vector3.up * 0.6f, size(len, 1.2f));
            EBox("Wall", mid + Vector3.up * 6.4f, size(len, 5.2f));
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 4f));
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (float)n);
                EBox("WindowFrame", p + Vector3.up * 2.5f, alongZ ? new Vector3(thick + 0.04f, 2.6f, 0.35f) : new Vector3(0.35f, 2.6f, thick + 0.04f));
            }
            EBox("WindowFrame", mid + Vector3.up * 1.25f, size(len, 0.1f) + (alongZ ? new Vector3(0.06f, 0f, 0f) : new Vector3(0f, 0f, 0.06f)));
            EBox("WindowFrame", mid + Vector3.up * 3.75f, size(len, 0.1f) + (alongZ ? new Vector3(0.06f, 0f, 0f) : new Vector3(0f, 0f, 0.06f)));
        }

        static void BuildEnvironment()
        {
            envGroups.Clear();
            urpCopies.Clear();
            var root = GO("Environment", null, Vector3.zero).transform;

            // ---------------- warehouse room ----------------
            var floor = Box("Floor", root, new Vector3(0f, -0.05f, 9f), new Vector3(24f, 0.1f, 26.2f), M("Floor"), true);
            floor.gameObject.AddComponent<FloorDropDetector>();
            var tp = floor.gameObject.AddComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea>();
            int tpMask = UnityEngine.XR.Interaction.Toolkit.InteractionLayerMask.GetMask("Teleport");
            if (tpMask != 0) tp.interactionLayers = tpMask;

            foreach (float lx in new[] { -1.6f, 1.6f, -5.25f, 5.25f }) EBox("Lane", new Vector3(lx, 0.003f, 9f), new Vector3(0.1f, 0.006f, 26f));
            EBox("Lane", new Vector3(0f, 0.003f, -0.9f), new Vector3(3.3f, 0.006f, 0.08f));
            Wall(new Vector3(-12f, 0f, -4f), new Vector3(-12f, 0f, 22f), 0.3f, true);
            Wall(new Vector3(12f, 0f, -4f), new Vector3(12f, 0f, 22f), 0.3f, true);
            Wall(new Vector3(-12f, 0f, -4f), new Vector3(12f, 0f, -4f), 0.3f, true);
            EBox("Wall", new Vector3(-7.5f, 4.5f, 22f), new Vector3(9f, 9f, 0.3f));
            EBox("Wall", new Vector3(7.5f, 4.5f, 22f), new Vector3(9f, 9f, 0.3f));
            EBox("Wall", new Vector3(0f, 7f, 22f), new Vector3(6f, 4f, 0.3f));
            EBox("Ceiling", new Vector3(0f, 9.05f, 9f), new Vector3(24.3f, 0.1f, 26.3f));
            for (int row = 0; row < 8; row++)
                foreach (float x in new[] { -4.8f, -1.6f, 1.6f, 4.8f })
                    EBox("Light", new Vector3(x, 8.97f, 0.65f + row * 2.9f), new Vector3(1.6f, 0.04f, 0.3f));
            foreach (float x in new[] { -2.5f, 2.5f }) EBox("Skylight", new Vector3(x, 8.98f, 10.5f), new Vector3(0.8f, 0.03f, 21f));

            // loading dock door + truck outside
            EBox("Lane", new Vector3(-3.1f, 2.5f, 22f), new Vector3(0.2f, 5f, 0.36f));
            EBox("Lane", new Vector3(3.1f, 2.5f, 22f), new Vector3(0.2f, 5f, 0.36f));
            EBox("Lane", new Vector3(0f, 5.1f, 22f), new Vector3(6.4f, 0.2f, 0.36f));
            EBox("TruckDark", new Vector3(-1.5f, 0.6f, 21.8f), new Vector3(0.3f, 0.4f, 0.2f));
            EBox("TruckDark", new Vector3(1.5f, 0.6f, 21.8f), new Vector3(0.3f, 0.4f, 0.2f));
            EBox("TruckBlue", new Vector3(0f, 2.15f, 25.8f), new Vector3(2.5f, 2.8f, 4.4f));
            EBox("TruckCab", new Vector3(0f, 2.15f, 23.58f), new Vector3(2.4f, 2.6f, 0.04f));
            EBox("TruckDark", new Vector3(0f, 2.15f, 23.55f), new Vector3(0.04f, 2.6f, 0.03f));
            EBox("TruckDark", new Vector3(0f, 0.6f, 26.2f), new Vector3(2.3f, 0.5f, 5.6f));
            EBox("TruckCab", new Vector3(0f, 1.6f, 29.0f), new Vector3(2.4f, 2.1f, 1.7f));
            foreach (float wz in new[] { 24.6f, 27.4f, 29.0f })
                foreach (float wx in new[] { -1.15f, 1.15f })
                    EB("Tire").Append(Cylinder, Matrix4x4.TRS(new Vector3(wx, 0.45f, wz), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.9f, 0.12f, 0.9f)), 0);

            // racks with boxes and crates (seed 4242, <= 400 goods)
            var rnd = new System.Random(4242);
            int goods = 0;
            foreach (int side in new[] { -1, 1 })
                foreach (float rx in new[] { 2.45f, 4.0f })
                {
                    float x = side * rx;
                    for (float z = 1.5f; z < 20f - 1e-3f; z += 2.7f)
                    {
                        float z2 = Mathf.Min(20f, z + 2.7f);
                        foreach (float zz in new[] { z, z2 })
                            foreach (float dx in new[] { -0.45f, 0.45f })
                                EBox("Rack", new Vector3(x + dx, 2.8f, zz), new Vector3(0.08f, 5.6f, 0.08f));
                        foreach (float y in new[] { 0.15f, 1.55f, 2.95f, 4.35f })
                        {
                            foreach (float dx in new[] { -0.45f, 0.45f })
                                EBox("RackBeam", new Vector3(x + dx, y, (z + z2) * 0.5f), new Vector3(0.06f, 0.12f, z2 - z));
                            float c = z + 0.15f;
                            while (c < z2 - 0.5f && goods < 400)
                            {
                                float w = (float)(0.6 + rnd.NextDouble() * 0.5);
                                if (c + w > z2 - 0.1f) break;
                                double kind = rnd.NextDouble();
                                if (kind < 0.12) { c += w + 0.1f; continue; }
                                EBox("Pallet", new Vector3(x, y + 0.11f, c + w * 0.5f), new Vector3(0.8f, 0.1f, w));
                                string mk = kind < 0.72 ? "BoxTan" : (kind < 0.88 ? "Crate" : "CrateOrange");
                                float hh = (float)(0.45 + rnd.NextDouble() * 0.6);
                                if (y > 4f) hh = Mathf.Min(hh, 0.9f);
                                EBox(mk, new Vector3(x, y + 0.16f + hh * 0.5f, c + w * 0.5f), new Vector3(0.78f, hh, w - 0.04f));
                                goods++;
                                c += w + 0.08f;
                            }
                        }
                    }
                }
            foreach (var kv in envGroups)
            {
                var mesh = SpeedProceduralMeshes.Save(kv.Value.ToMesh("Env_" + kv.Key));
                MeshGO("Env_" + kv.Key, root, mesh, new[] { M(kv.Key) ?? M("SignFrame") }, Vector3.zero, Quaternion.identity, Vector3.one, false);
            }

            // room colliders (walls are solid, windows included), racks, truck, outside boundary
            var cols = GO("Colliders", root, Vector3.zero).transform;
            System.Action<Vector3, Vector3> col = (c, s) => GO("Col", cols, c).AddComponent<BoxCollider>().size = s;
            col(new Vector3(-12f, 4.5f, 9f), new Vector3(0.3f, 9f, 26f)); col(new Vector3(12f, 4.5f, 9f), new Vector3(0.3f, 9f, 26f));
            col(new Vector3(0f, 4.5f, -4f), new Vector3(24f, 9f, 0.3f));
            col(new Vector3(-7.5f, 4.5f, 22f), new Vector3(9f, 9f, 0.3f)); col(new Vector3(7.5f, 4.5f, 22f), new Vector3(9f, 9f, 0.3f));
            col(new Vector3(0f, 7f, 22f), new Vector3(6f, 4f, 0.3f));
            col(new Vector3(0f, 1.6f, 26.4f), new Vector3(2.6f, 3.2f, 7.2f));
            foreach (int side in new[] { -1, 1 }) foreach (float rx in new[] { 2.45f, 4.0f }) col(new Vector3(side * rx, 2.8f, 10.75f), new Vector3(1.0f, 5.6f, 18.6f));
            col(new Vector3(-26f, 3f, 20f), new Vector3(0.5f, 6f, 60f)); col(new Vector3(26f, 3f, 20f), new Vector3(0.5f, 6f, 60f));
            col(new Vector3(0f, 3f, 48f), new Vector3(52f, 6f, 0.5f));

            // ZONE A sign on the left rack
            Vector3 sp = new Vector3(-1.97f, 3.3f, 4.0f);
            var sign = GO("Sign_ZoneA", root, sp, FaceEye(sp, true)).transform;
            Box("Frame", sign, new Vector3(0f, 0f, 0.02f), new Vector3(1.04f, 0.64f, 0.03f), M("SignFrame"));
            Box("Plate", sign, Vector3.zero, new Vector3(0.98f, 0.58f, 0.02f), M("Sign"));
            Label3D("Text", sign, new Vector3(0f, 0f, -0.015f), Quaternion.identity, "ZONE A", 3.6f, SpeedTheme.Hex(0x2B2E3A), 0.95f, 0.5f);
            Box("Hanger", sign, new Vector3(0f, 0.7f, 0.02f), new Vector3(0.03f, 0.8f, 0.03f), M("SignFrame"));
            SetStaticRecursive(root.gameObject);
            Note("warehouse room built; rack goods " + goods);

            // ---------------- outside: the user's pack only ----------------
            var outside = GO("Outside", null, Vector3.zero).transform;
            var grassSrc = AssetDatabase.LoadAssetAtPath<Material>(PackDir + "FBX/Materials/Green.1.mat");
            var ground = Box("OutsideGround", outside, new Vector3(0f, -0.08f, 15f), new Vector3(140f, 0.1f, 140f), UrpCopy(grassSrc) ?? M("Floor"), true);
            ground.gameObject.AddComponent<FloorDropDetector>();
            var tp2 = ground.gameObject.AddComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea>();
            if (tpMask != 0) tp2.interactionLayers = tpMask;
            var rnd2 = new System.Random(777);
            System.Func<double, double, float> R = (a, b) => (float)(a + rnd2.NextDouble() * (b - a));
            int placed = 0;
            var terrG = GO("Nature_Terrain", outside, Vector3.zero).transform;
            var mtsG = GO("Nature_Mountains", outside, Vector3.zero).transform;
            var env1 = PlacePack("Environment_1", terrG, new Vector3(0f, -0.1f, 46f), 0f, 1.3f, true);
            if (env1 != null) placed++;
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Sin(a) * 42f, -1.0f, 12f + Mathf.Cos(a) * 42f);
                if (PlacePack(i % 2 == 0 ? "Terrain_1" : "Terrain_2", terrG, pos, i * 37f, 1.3f, true) != null) placed++;
            }
            string[] mt = { "Mounting_1", "Mounting_2", "Mounting_3" };
            for (int i = 0; i < 16; i++)
            {
                float a = (i * 22.5f + R(-6, 6)) * Mathf.Deg2Rad, d = R(70, 85);
                if (PlacePack(mt[i % 3], mtsG, new Vector3(Mathf.Sin(a) * d, -1f, 12f + Mathf.Cos(a) * d), R(0, 360), R(1.8, 2.8), true) != null) placed++;
            }
            System.Action<string, string[], int, float, float, float, float> scatter = (group, names, count, rMin, rMax, sMin, sMax) =>
            {
                var gt = GO(group, outside, Vector3.zero).transform;
                int made = 0, guard = 0;
                while (made < count && guard++ < count * 60)
                {
                    float a = R(0, 360) * Mathf.Deg2Rad, d = R(rMin, rMax);
                    var p2 = new Vector2(Mathf.Sin(a) * d, 10f + Mathf.Cos(a) * d);
                    if (Blocked(p2, 1f)) continue;
                    if (PlacePack(names[rnd2.Next(names.Length)], gt, new Vector3(p2.x, 0f, p2.y), R(0, 360), R(sMin, sMax), true) == null) continue;
                    made++; placed++;
                }
            };
            scatter("Nature_Trees", new[] { "Tree_1", "Tree_2", "Tree_3" }, 40, 17f, 40f, 0.8f, 1.2f);
            scatter("Nature_Rocks", new[] { "Rock_1", "Rock_2", "Rock_3", "Rock_4", "Rock_5", "Rock_6" }, 18, 16f, 36f, 0.6f, 1.2f);
            scatter("Nature_Bushes", new[] { "Bush_1", "Bush_2", "Bush_3" }, 30, 15f, 32f, 0.6f, 1.0f);
            scatter("Nature_Plants", new[] { "Plant_1", "Plant_2", "Plant_3", "Plant_4", "Plant_5", "Plant_6", "Plant_7" }, 40, 15f, 30f, 0.7f, 1.2f);
            scatter("Nature_Logs", new[] { "Log_1", "Log_2", "Log_3" }, 10, 16f, 30f, 0.9f, 1.2f);
            scatter("Nature_Stones", new[] { "Stone_1" }, 30, 15f, 28f, 0.8f, 2f);
            scatter("Nature_Grass", new[] { "Grass_1", "Grass_2" }, 120, 14.5f, 30f, 1.2f, 2.2f);
            SetStaticRecursive(outside.gameObject);
            Note("outside from the uploaded pack: " + placed + " prefab instances, " + urpCopies.Count + " URP material copies");
        }
    }
}