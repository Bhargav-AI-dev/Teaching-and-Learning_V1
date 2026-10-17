using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DistanceDisplacement.Editor
{
    public static partial class DDSceneBuilder
    {
        static readonly Vector3 L2PondCenter = new Vector3(-32.6f, 0f, 0.6f);
        static readonly Vector3 L2BoulderCenter = new Vector3(-35.6f, 0f, 0.4f);

        static void BuildLighting(Transform world)
        {
            var sun = new GameObject("Sun (warm, 45 deg from upper-left)").AddComponent<Light>();
            sun.transform.SetParent(world, false);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(45f, 52f, 0f);
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            // Realtime only: no baked/realtime GI and no auto-generate (nothing bakes in the background).
            string lsPath = Root + "/Materials/DD_LightingSettings.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
            if (ls == null) { ls = new LightingSettings { name = "DD_LightingSettings" }; AssetDatabase.CreateAsset(ls, lsPath); }
            ls.bakedGI = false; ls.realtimeGI = false; ls.autoGenerate = false;
            EditorUtility.SetDirty(ls);
            Lightmapping.lightingSettings = ls;
            sun.lightmapBakeType = LightmapBakeType.Realtime;
            var sky = Mat("Materials/Ground/M_Sky_Placeholder", Color.white, unlit: true);
            string skyPath = Root + "/Materials/Ground/M_Sky.mat";
            var skybox = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (skybox == null) { skybox = new Material(Shader.Find("Skybox/Procedural")); AssetDatabase.CreateAsset(skybox, skyPath); }
            skybox.SetColor("_SkyTint", new Color(0.5f, 0.68f, 0.98f));
            skybox.SetColor("_GroundColor", new Color(0.55f, 0.66f, 0.6f));
            skybox.SetFloat("_AtmosphereThickness", 1.0f);
            skybox.SetFloat("_Exposure", 1.45f);
            skybox.SetFloat("_SunSize", 0.03f);
            EditorUtility.SetDirty(skybox);
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(sky));
            RenderSettings.skybox = skybox;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.7f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.4f, 0.32f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.95f);
            RenderSettings.fogDensity = 0.0032f;

            var profilePath = Root + "/Materials/DD_PostProcess.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, profilePath); }
            foreach (var c in profile.components.ToList()) { profile.Remove(c.GetType()); }
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(profilePath)) if (o != profile) Object.DestroyImmediate(o, true);
            var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(0.35f); bloom.threshold.Override(1.05f); bloom.scatter.Override(0.6f);
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var color = profile.Add<ColorAdjustments>(true); color.saturation.Override(10f); color.postExposure.Override(0.3f); color.contrast.Override(4f);
            foreach (var c in profile.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("Post-processing (mild bloom, ACES, +10 saturation)").AddComponent<Volume>();
            volume.transform.SetParent(world, false);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        static float DistanceToPolyline(Vector3 p, DDPath path)
        {
            path.Project(p, out float lateral);
            return lateral;
        }

        /// <summary>Gently rolling low-poly meadow, flat wherever anyone walks, rising into hills far away.</summary>
        static void BuildGround(Transform world, PathBundle paths)
        {
            const float cell = 3f;
            const float x0 = -96f, x1 = 96f, z0 = -60f, z1 = 108f;
            int nx = Mathf.RoundToInt((x1 - x0) / cell), nz = Mathf.RoundToInt((z1 - z0) / cell);
            var flatZones = new[] { new Bounds(new Vector3(0, 0, 8), new Vector3(30, 1, 40)), new Bounds(new Vector3(-34, 0, 0), new Vector3(30, 1, 30)), new Bounds(new Vector3(40, 0, 6), new Vector3(24, 1, 46)) };
            float H(float x, float z)
            {
                var p = new Vector3(x, 0, z);
                float d = float.MaxValue;
                foreach (var b in flatZones) d = Mathf.Min(d, Mathf.Sqrt(b.SqrDistance(p)));
                float n = Mathf.PerlinNoise(x * 0.045f + 11f, z * 0.045f + 7f) * 2.2f + Mathf.PerlinNoise(x * 0.13f, z * 0.13f) * 0.5f;
                float rise = Mathf.Clamp01((d - 4f) / 18f);
                float edge = Mathf.Max(0f, Mathf.Max(Mathf.Abs(x) - 70f, Mathf.Max(z - 85f, -z - 40f))) * 0.55f;
                return rise * n + edge - (d < 1f ? 0f : 0.02f);
            }
            var mb = new DDMeshBuilder();
            var grass = new[] { DDPalette.Grass1, DDPalette.Grass2, DDPalette.Grass3, DDPalette.Grass4 };
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float xa = x0 + i * cell, xb = xa + cell, za = z0 + j * cell, zb = za + cell;
                    var a = new Vector3(xa, H(xa, za), za); var b = new Vector3(xb, H(xb, za), za);
                    var c = new Vector3(xb, H(xb, zb), zb); var d = new Vector3(xa, H(xa, zb), zb);
                    var g1 = grass[(int)(Mathf.PerlinNoise(xa * 0.21f + 3f, za * 0.21f) * 3.99f) % 4];
                    var g2 = grass[(int)(Mathf.PerlinNoise(xb * 0.19f, zb * 0.23f + 5f) * 3.99f) % 4];
                    mb.Tri(a, d, c, g1);
                    mb.Tri(a, c, b, g2);
                }
            var mesh = SaveMesh(mb.Build("Meadow"), Gen("Ground_Meadow"));
            var go = MeshObject("Meadow (low-poly grass)", world, mesh, PaletteMaterial, true, false);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            Log("Meadow: " + DDMeshTools.TriangleCount(mesh) + " triangles");

            // Smooth low-poly dirt clearing around the signpost (like the reference foreground).
            var cv = new List<Vector3>(); var ct = new List<int>(); var cuv = new List<Vector2>();
            cv.Add(new Vector3(0f, 0.008f, -1.6f)); cuv.Add(new Vector2(0f, -0.8f));
            for (int i = 0; i < 40; i++)
            {
                float a = i * Mathf.PI * 2f / 40f; float wob = 1f + 0.08f * Mathf.Sin(a * 3f + 1f) + 0.05f * Mathf.Sin(a * 5f);
                var q = new Vector3(Mathf.Cos(a) * 4.6f * wob, 0.008f, -1.6f + Mathf.Sin(a) * 3.4f * wob);
                cv.Add(q); cuv.Add(new Vector2(q.x * 0.5f, q.z * 0.5f));
                ct.AddRange(new[] { 0, 1 + (i + 1) % 40, 1 + i });
            }
            var cm = DDMeshTools.Make("StartClearing", cv, ct, cuv, null, false);
            cm.SetNormals(Enumerable.Repeat(Vector3.up, cv.Count).ToList());
            MeshObject("Dirt clearing (start)", world, SaveMesh(cm, Gen("Ground_StartClearing")), Mat("Materials/Ground/M_StartClearing", DDPalette.Clearing, 0.05f, DDAssetPrep.DirtTexture()), true, false);
            // Dirt patches at both home gates: the supplied ground_02 scan, decimated.
            var clearing = DDAssetPrep.GroundClearingPrefab();
            foreach (var (pos, yaw) in new[] { (S2 + new Vector3(0f, 0f, -3.2f), 0f), (S3 + new Vector3(0f, 0f, -3.2f), 0f) })
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(clearing, world);
                inst.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            }
        }

        static void BuildPonds(Transform world)
        {
            var water = Mat("Materials/Water/M_Water", new Color(0.24f, 0.55f, 0.88f), 0.93f);
            water.SetTexture("_BumpMap", DDAssetPrep.WaterNormal());
            water.SetFloat("_BumpScale", 0.35f);
            water.EnableKeyword("_NORMALMAP");
            water.SetTextureScale("_BumpMap", new Vector2(6f, 6f));
            EditorUtility.SetDirty(water);
            var pond = Enumerable.Range(0, 48).Select(i =>
            {
                float t = i * Mathf.PI * 2f / 48f;
                return new Vector3(5.0f + 3.1f * Mathf.Cos(t) + 0.4f * Mathf.Sin(3 * t), 0f, 7.6f + 4.9f * Mathf.Sin(t));
            }).ToArray();
            MakePond(world, "Pond (Level 1, under the boardwalk)", pond, new Vector3(5.0f, 0f, 7.6f), water);
            var small = Enumerable.Range(0, 32).Select(i =>
            {
                float t = i * Mathf.PI * 2f / 32f;
                return L2PondCenter + new Vector3(2.1f * Mathf.Cos(t) + 0.2f * Mathf.Sin(2 * t), 0f, 1.9f * Mathf.Sin(t));
            }).ToArray();
            MakePond(world, "Pond (Level 2, blocks the straight line)", small, L2PondCenter, water);
        }

        static void MakePond(Transform world, string name, Vector3[] outline, Vector3 center, Material water)
        {
            var root = Child(world, name);
            var bank = new DDMeshBuilder();
            for (int i = 0; i < outline.Length; i++)
            {
                var a = outline[i]; var b = outline[(i + 1) % outline.Length];
                var ao = center + (a - center) * 1.12f; var bo = center + (b - center) * 1.12f;
                bank.Quad(ao + Vector3.up * 0.009f, a + Vector3.up * 0.009f, b + Vector3.up * 0.009f, bo + Vector3.up * 0.009f, DDPalette.Bank);
            }
            MeshObject("Bank", root, SaveMesh(bank.Build("Bank"), Gen("Pond_Bank_" + name.GetHashCode().ToString("X"))), PaletteMaterial, true, false);
            var v = new List<Vector3> { center + Vector3.up * 0.016f }; var t = new List<int>(); var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            foreach (var p in outline) { v.Add(p + Vector3.up * 0.016f); uv.Add(new Vector2(p.x * 0.1f, p.z * 0.1f)); }
            for (int i = 0; i < outline.Length; i++) t.AddRange(new[] { 0, 1 + (i + 1) % outline.Length, 1 + i });
            uv[0] = new Vector2(center.x * 0.1f, center.z * 0.1f);
            var mesh = DDMeshTools.Make("Water", v, t, uv, null, false);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, v.Count).ToList());
            mesh.RecalculateTangents();
            var go = MeshObject("Water", root, SaveMesh(mesh, Gen("Pond_Water_" + name.GetHashCode().ToString("X"))), water, false, false);
            go.AddComponent<DDWaterScroll>();
        }

        static void BuildMountainsAndClouds(Transform world)
        {
            var rng = new System.Random(42);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var mb = new DDMeshBuilder();
            var center = new Vector3(0f, 0f, 15f);
            var tints = new[] { DDPalette.Mountain1, DDPalette.Mountain2, DDPalette.Mountain3 };
            int count = 26;
            for (int i = 0; i < count; i++)
            {
                float ang = i * 360f / count + R(-5f, 5f);
                float dist = R(185f, 270f);
                var p = center + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * dist;
                float h = R(55f, 120f), r = h * R(0.75f, 1.05f); int seg = rng.Next(6, 9); float rot = R(0f, 6.28f);
                float snow = R(0.62f, 0.72f);
                mb.Cone(p + Vector3.down * 8f, r, (h + 8f) * snow, seg, tints[rng.Next(3)], rot, r * (1f - snow) * 1.02f);
                mb.Cone(p + Vector3.up * (h * snow - 8f * (1 - snow)), r * (1f - snow) * 1.02f, h * (1f - snow) + 8f * (1 - snow), seg, DDPalette.Snow, rot);
            }
            MeshObject("Snowy low-poly mountains", world, SaveMesh(mb.Build("Mountains"), Gen("World_Mountains")), PaletteMaterial, true, false);

            var cb = new DDMeshBuilder();
            var blob = DDMeshTools.Boulder("cloud", 7, 0.55f);
            for (int i = 0; i < 16; i++)
            {
                float ang = R(-150f, 150f) + (i % 4 == 0 ? 180f : 0f);
                var p = center + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * R(90f, 200f) + Vector3.up * R(42f, 75f);
                int puffs = rng.Next(3, 6); float s = R(5f, 9f);
                for (int k = 0; k < puffs; k++)
                {
                    var off = new Vector3(R(-1.6f, 1.6f) * s, R(-0.2f, 0.4f) * s, R(-0.6f, 0.6f) * s);
                    float sc = s * R(0.8f, 1.25f);
                    cb.AddMesh(blob, Matrix4x4.TRS(p + off, Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(sc * 1.3f, sc * 0.75f, sc)), k % 2 == 0 ? DDPalette.Cloud : DDPalette.CloudShade);
                }
            }
            var clouds = MeshObject("Low-poly clouds", world, SaveMesh(cb.Build("Clouds"), Gen("World_Clouds")), Mat("Materials/Ground/M_Cloud", Color.white, 0f, emission: new Color(0.35f, 0.38f, 0.42f)), true, false);
            clouds.GetComponent<MeshRenderer>().sharedMaterial.SetTexture("_BaseMap", null);
        }
    }
}



