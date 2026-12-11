using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DistanceTimeGraph.EditorTools
{
    /// Gives the Distance Time Graph scene a realistic look without rebuilding it: PBR textures (CC0, Poly Haven) on
    /// the road, concrete, stone, metal and wood; box meshes with metre-scaled UVs so those textures never stretch;
    /// an HDRI sky turned to sit behind the sun; a reflection probe; and a light bloom that leaves the graph UI's
    /// colours alone. Safe to run again; Undo reverts the scene part.
    public static class DtgRealism
    {
        const string Tex = "Textures/Realistic/";
        /// Longitude of the sun in DTG_Sky_PartlyCloudy_4k.hdr (Unity panoramic convention), measured from the image.
        public const float HdriSunLongitude = 34.23f;

        struct TexSet { public Texture2D albedo, normal, mask; }

        [MenuItem("Tools/Distance Time Graph/Apply Realistic Look")]
        static void Menu()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != DtgBuilder.ScenePath)
            {
                if (!EditorUtility.DisplayDialog("Distance Time Graph", "Open " + DtgBuilder.ScenePath + " and apply the realistic look?", "Open", "Cancel")) return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(DtgBuilder.ScenePath, OpenSceneMode.Single);
            }
            if (Apply())
                EditorUtility.DisplayDialog("Distance Time Graph", "Realistic look applied. Save the scene (Ctrl+S) to keep it; Edit > Undo reverts the scene changes.", "OK");
        }

        public static bool Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[DTG] Exit Play Mode before applying the realistic look.");
                return false;
            }
            string root = ModuleRoot();
            if (root == null) { Debug.LogError("[DTG] Realistic textures not found (DTG_Asphalt_Albedo)."); return false; }

            var scene = SceneManager.GetActiveScene();
            if (File.Exists(scene.path))
            {
                Directory.CreateDirectory("Backups/DistanceTimeGraph");
                File.Copy(scene.path, "Backups/DistanceTimeGraph/" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_before_realism.unity", true);
            }
            Undo.SetCurrentGroupName("DTG Realistic Look");
            int group = Undo.GetCurrentGroup();

            ConfigureImporters(root);
            var textured = ConfigureMaterials(root);
            int boxes = RetileBoxes(scene, root, textured);
            var level = Object.FindAnyObjectByType<LevelManager>();
            var sky = ConfigureSky(root, level);
            var sceneRoot = FindRoot(scene);
            ConfigurePostFx(root, sceneRoot, scene);
            ConfigureReflectionProbe(sceneRoot);
            int clouds = HideHighClouds(scene);
            if (level != null && level.sun != null)
            {
                Undo.RecordObject(level.sun, "DTG sun");
                level.sun.shadowStrength = 0.85f;
            }

            Undo.CollapseUndoOperations(group);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[DTG] Realistic look applied: {textured.Count} PBR materials, {boxes} boxes re-UV'd, HDRI sky {(sky != null ? "on" : "missing")}, {clouds} high cartoon clouds hidden.");
            return true;
        }

        // ---------------- textures ----------------

        static string ModuleRoot()
        {
            foreach (var guid in AssetDatabase.FindAssets("DTG_Asphalt_Albedo t:Texture2D"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                int i = p.IndexOf("/" + Tex);
                if (i > 0) return p.Substring(0, i);
            }
            return null;
        }

        static void ConfigureImporters(string root)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { root + "/" + Tex.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                string n = Path.GetFileNameWithoutExtension(path);
                bool changed = false;
                void Set<T>(T current, T wanted, System.Action<T> apply) { if (!EqualityComparer<T>.Default.Equals(current, wanted)) { apply(wanted); changed = true; } }

                if (path.EndsWith(".hdr"))
                {
                    // Equirectangular sky for Skybox/Panoramic: no mips (they leave a seam at the wrap), clamped poles.
                    Set(ti.textureShape, TextureImporterShape.Texture2D, v => ti.textureShape = v);
                    Set(ti.mipmapEnabled, false, v => ti.mipmapEnabled = v);
                    Set(ti.wrapModeU, TextureWrapMode.Repeat, v => ti.wrapModeU = v);
                    Set(ti.wrapModeV, TextureWrapMode.Clamp, v => ti.wrapModeV = v);
                    Set(ti.maxTextureSize, 4096, v => ti.maxTextureSize = v);
                    Set(ti.textureCompression, TextureImporterCompression.CompressedHQ, v => ti.textureCompression = v);
                }
                else
                {
                    bool normal = n.EndsWith("_Normal"), mask = n.EndsWith("_Mask");
                    Set(ti.textureType, normal ? TextureImporterType.NormalMap : TextureImporterType.Default, v => ti.textureType = v);
                    if (!normal) Set(ti.sRGBTexture, !mask, v => ti.sRGBTexture = v);
                    if (mask) Set(ti.alphaSource, TextureImporterAlphaSource.FromInput, v => ti.alphaSource = v);
                    Set(ti.mipmapEnabled, true, v => ti.mipmapEnabled = v);
                    Set(ti.anisoLevel, 8, v => ti.anisoLevel = v);
                    Set(ti.wrapMode, TextureWrapMode.Repeat, v => ti.wrapMode = v);
                    Set(ti.maxTextureSize, 2048, v => ti.maxTextureSize = v);
                }
                if (changed) ti.SaveAndReimport();
            }
        }

        static TexSet Load(string root, string name) => new TexSet
        {
            albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{root}/{Tex}DTG_{name}_Albedo.jpg"),
            normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{root}/{Tex}DTG_{name}_Normal.jpg"),
            mask = AssetDatabase.LoadAssetAtPath<Texture2D>($"{root}/{Tex}DTG_{name}_Mask.png"),
        };

        // ---------------- materials ----------------

        static HashSet<Material> ConfigureMaterials(string root)
        {
            var asphalt = Load(root, "Asphalt");
            var concrete = Load(root, "Concrete");
            var stone = Load(root, "StoneBrick");
            var metal = Load(root, "MetalPlate");
            var wood = Load(root, "WoodPlanks");
            var done = new HashSet<Material>();
            void Do(string mat, TexSet t, float tileMetres, Color tint, float smooth = 1f, float bump = 1f, float ao = 1f)
            {
                var m = LoadMaterial(root, mat);
                if (m == null || t.albedo == null) { Debug.LogWarning("[DTG] skipped " + mat); return; }
                Pbr(m, t, tileMetres, tint, smooth, bump, ao);
                done.Add(m);
            }
            // Tile sizes divide the 5 m road module so the asphalt runs on without seams between modules.
            Do("DTG_Road", asphalt, 2.5f, new Color(0.82f, 0.82f, 0.85f), smooth: 0.9f);
            Do("DTG_Deck", concrete, 3f, new Color(0.72f, 0.74f, 0.78f));
            Do("DTG_Platform", concrete, 3f, new Color(0.8f, 0.81f, 0.84f));
            Do("DTG_Stone", stone, 2f, new Color(0.86f, 0.84f, 0.8f));
            Do("DTG_Rail", metal, 1f, new Color(0.78f, 0.8f, 0.84f), smooth: 0.9f);
            Do("DTG_Bollard", metal, 1f, new Color(0.42f, 0.45f, 0.5f), smooth: 0.8f);
            Do("DTG_Wood", wood, 2f, Color.white);

            // Glossier paint on the learner's car so it picks up the sky in the reflection probe.
            var car = LoadMaterial(root, "DTG_CarBody");
            if (car != null)
            {
                Undo.RecordObject(car, "DTG car paint");
                car.SetFloat("_Smoothness", 0.72f);
                car.SetFloat("_Metallic", 0.15f);
                car.SetFloat("_EnvironmentReflections", 1f);
                car.SetFloat("_SpecularHighlights", 1f);
                EditorUtility.SetDirty(car);
            }
            return done;
        }

        static Material LoadMaterial(string root, string name) => AssetDatabase.LoadAssetAtPath<Material>($"{root}/Materials/{name}.mat");

        static void Pbr(Material m, TexSet t, float tileMetres, Color tint, float smooth, float bump, float ao)
        {
            Undo.RecordObject(m, "DTG PBR material");
            var scale = Vector2.one / tileMetres;   // the boxes' UVs are in metres
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BaseMap", t.albedo);
            m.SetTextureScale("_BaseMap", scale);
            m.SetTextureOffset("_BaseMap", Vector2.zero);
            if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", t.albedo); m.SetTextureScale("_MainTex", scale); }

            m.SetFloat("_WorkflowMode", 1f);   // metallic
            m.SetTexture("_MetallicGlossMap", t.mask);   // R metallic, A smoothness
            m.SetFloat("_SmoothnessTextureChannel", 0f);
            m.SetFloat("_Smoothness", smooth);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");

            m.SetTexture("_BumpMap", t.normal);
            m.SetFloat("_BumpScale", bump);
            m.EnableKeyword("_NORMALMAP");

            m.SetTexture("_OcclusionMap", t.mask);   // URP reads occlusion from G
            m.SetFloat("_OcclusionStrength", ao);
            m.EnableKeyword("_OCCLUSIONMAP");

            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            m.SetFloat("_EnvironmentReflections", 1f);
            m.SetFloat("_SpecularHighlights", 1f);
            EditorUtility.SetDirty(m);
        }

        // ---------------- metre-scaled box meshes ----------------

        /// Unity's cube maps the whole texture onto each face, so a 0.5 x 4.8 m post and a 12 x 17 m slab would show the
        /// texture at wildly different sizes. Each textured box gets a cube whose UVs are in metres for its size.
        static int RetileBoxes(Scene scene, string root, HashSet<Material> textured)
        {
            string folder = root + "/Generated/MeterBoxes";
            Directory.CreateDirectory(folder);
            var cache = new Dictionary<string, Mesh>();
            int count = 0;
            foreach (var go in scene.GetRootGameObjects())
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || !textured.Contains(r.sharedMaterial)) continue;
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                bool builtinCube = mesh.name == "Cube" && AssetDatabase.GetAssetPath(mesh) == "Library/unity default resources";
                bool ours = AssetDatabase.GetAssetPath(mesh).StartsWith(folder);
                if (!builtinCube && !ours) continue;

                var s = mf.transform.lossyScale;
                s = new Vector3(Round(Mathf.Abs(s.x)), Round(Mathf.Abs(s.y)), Round(Mathf.Abs(s.z)));
                string key = string.Format(CultureInfo.InvariantCulture, "DTG_Box_{0}x{1}x{2}", s.x, s.y, s.z);
                if (!cache.TryGetValue(key, out var box))
                {
                    string path = $"{folder}/{key}.asset";
                    box = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (box == null)
                    {
                        box = MeterBox(s);
                        box.name = key;
                        AssetDatabase.CreateAsset(box, path);
                    }
                    cache[key] = box;
                }
                if (mf.sharedMesh == box) continue;
                Undo.RecordObject(mf, "DTG box UVs");
                mf.sharedMesh = box;
                count++;
            }
            return count;
        }

        static float Round(float v) => Mathf.Round(v * 1000f) / 1000f;

        static Mesh MeterBox(Vector3 s)
        {
            // For each face: outward normal, then the axes the texture's U and V run along (V is up on the sides).
            var faces = new[]
            {
                (n: Vector3.right,   u: Vector3.forward, v: Vector3.up),
                (n: Vector3.left,    u: Vector3.forward, v: Vector3.up),
                (n: Vector3.forward, u: Vector3.right,   v: Vector3.up),
                (n: Vector3.back,    u: Vector3.right,   v: Vector3.up),
                (n: Vector3.up,      u: Vector3.right,   v: Vector3.forward),
                (n: Vector3.down,    u: Vector3.right,   v: Vector3.forward),
            };
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var corners = new[] { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) };
            foreach (var f in faces)
            {
                int b = verts.Count;
                foreach (var c in corners)
                {
                    var p = f.n * 0.5f + f.u * c.x + f.v * c.y;
                    var metres = Vector3.Scale(p, s);
                    verts.Add(p);
                    normals.Add(f.n);
                    uvs.Add(new Vector2(Vector3.Dot(metres, f.u), Vector3.Dot(metres, f.v)));
                }
                // Unity's front faces have Cross(b - a, c - a) pointing outward.
                bool flip = Vector3.Dot(Vector3.Cross(verts[b + 1] - verts[b], verts[b + 2] - verts[b]), f.n) < 0f;
                if (flip) tris.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                else tris.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------------- sky ----------------

        static Material ConfigureSky(string root, LevelManager level)
        {
            var hdr = AssetDatabase.LoadAssetAtPath<Texture2D>($"{root}/{Tex}DTG_Sky_PartlyCloudy_4k.hdr");
            if (hdr == null) return null;
            string path = $"{root}/Materials/DTG_Sky_HDRI.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Panoramic")) { name = "DTG_Sky_HDRI" };
                AssetDatabase.CreateAsset(sky, path);
            }
            Undo.RecordObject(sky, "DTG sky");
            sky.SetTexture("_MainTex", hdr);
            sky.SetFloat("_Mapping", 1f);   // latitude-longitude
            sky.DisableKeyword("_MAPPING_6_FRAMES_LAYOUT");
            sky.SetFloat("_ImageType", 0f); // 360 degrees
            sky.SetFloat("_MirrorOnBack", 0f);
            sky.SetFloat("_Layout", 0f);
            sky.SetFloat("_Exposure", 0.9f);
            sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));   // neutral (the shader doubles it)

            var sun = level != null && level.sun != null ? level.sun : RenderSettings.sun;
            if (sun != null) sky.SetFloat("_Rotation", LevelManager.SkyRotationFor(sun.transform.forward, HdriSunLongitude));
            EditorUtility.SetDirty(sky);

            RenderSettings.skybox = sky;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            if (level != null)
            {
                // LevelManager re-applies its skybox each course, so it must point at the HDRI too.
                Undo.RecordObject(level, "DTG sky");
                level.skybox = sky;
                level.skySunLongitude = HdriSunLongitude;
                PrefabUtility.RecordPrefabInstancePropertyModifications(level);
            }
            return sky;
        }

        // ---------------- post-processing ----------------

        static void ConfigurePostFx(string root, Transform sceneRoot, Scene scene)
        {
            string path = $"{root}/Generated/DTG_PostFX.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            // No tonemapping and a high bloom threshold: the graph, panels and labels are world-space UI drawn in the
            // same pass, so their colours (white = 1.0) must come through unchanged. Only emissive lights glow.
            var bloom = Fx<Bloom>(profile);
            bloom.threshold.Override(1.3f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.65f);
            bloom.highQualityFiltering.Override(false);   // cheaper on standalone headsets
            var tone = Fx<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.None);
            var grade = Fx<ColorAdjustments>(profile);
            grade.contrast.Override(6f);
            grade.saturation.Override(4f);
            EditorUtility.SetDirty(profile);

            Volume volume = null;
            foreach (var go in scene.GetRootGameObjects())
            foreach (var v in go.GetComponentsInChildren<Volume>(true))
                if (v.name == "PostFX Volume") volume = v;
            if (volume == null)
            {
                var go = new GameObject("PostFX Volume");
                Undo.RegisterCreatedObjectUndo(go, "DTG post fx");
                if (sceneRoot != null) go.transform.SetParent(sceneRoot, false);
                volume = go.AddComponent<Volume>();
            }
            Undo.RecordObject(volume, "DTG post fx");
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;

            // Post-processing only on the player's eyes; the rear-view monitor camera stays cheap.
            foreach (var go in scene.GetRootGameObjects())
            foreach (var cam in go.GetComponentsInChildren<Camera>(true))
            {
                if (cam.targetTexture != null) continue;
                var data = cam.GetUniversalAdditionalCameraData();
                if (data == null || data.renderPostProcessing) continue;
                Undo.RecordObject(data, "DTG post fx");
                data.renderPostProcessing = true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(data);
            }
        }

        static T Fx<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T c)) return c;
            c = profile.Add<T>(true);
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }

        // ---------------- reflections and clouds ----------------

        static void ConfigureReflectionProbe(Transform sceneRoot)
        {
            const string name = "Sky Reflection Probe";
            var existing = sceneRoot != null ? sceneRoot.Find(name) : null;
            var go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null)
            {
                Undo.RegisterCreatedObjectUndo(go, "DTG reflection probe");
                if (sceneRoot != null) go.transform.SetParent(sceneRoot, false);
            }
            go.transform.position = new Vector3(0f, 6f, 40f);   // over the middle of the road
            var probe = go.GetComponent<ReflectionProbe>();
            if (probe == null) probe = Undo.AddComponent<ReflectionProbe>(go);
            Undo.RecordObject(probe, "DTG reflection probe");
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;   // one capture at load, no per-frame cost
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 128;
            probe.hdr = true;
            probe.size = new Vector3(240f, 120f, 280f);
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = ~(1 << 5);   // not the UI layer
            probe.importance = 1;
        }

        /// The HDRI already has real clouds overhead; the low-poly ones up there clash with it. The cloud sea below
        /// the road stays, it is what makes the road float.
        static int HideHighClouds(Scene scene)
        {
            int n = 0;
            foreach (var go in scene.GetRootGameObjects())
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "CloudsBelow") continue;
                foreach (Transform c in t)
                {
                    if (c.position.y < 20f || !c.gameObject.activeSelf) continue;
                    Undo.RecordObject(c.gameObject, "DTG clouds");
                    c.gameObject.SetActive(false);
                    n++;
                }
            }
            return n;
        }

        static Transform FindRoot(Scene scene)
        {
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "DistanceTimeGraph") return go.transform;
            return null;
        }
    }
}