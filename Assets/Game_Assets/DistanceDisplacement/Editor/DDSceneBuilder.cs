using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DistanceDisplacement.Editor
{
    /// <summary>
    /// Rebuilds Assets/Scenes/Distance_And_Displacement.unity from code + data (idempotent).
    /// Menus: Tools/Distance And Displacement/1. Prepare Assets, 2. Build Scene, 3. Validate.
    /// </summary>
    public static partial class DDSceneBuilder
    {
        public const string Root = "Assets/Game_Assets/DistanceDisplacement";
        public const string ScenePath = "Assets/Scenes/Distance_And_Displacement.unity";
        public const string GeneratedPath = Root + "/Models/Generated";
        public const string WorkPath = "Work/DistanceDisplacement";
        public const int MiniOnlyLayer = 1;   // built-in "TransparentFX": tags only the mini cameras see
        public const int UiLayer = 5;         // built-in "UI": lesson panels (hidden from map/mini cameras)

        // Exact layout (1 unit = 1 m).
        public static readonly Vector3 S1 = Vector3.zero, E1 = new Vector3(0f, 0f, 15f);
        public static readonly Vector3 Eye1 = new Vector3(0f, 0f, -2.2f);
        public const float SignpostZ = -0.5f;
        public static readonly Vector3 S2 = new Vector3(-40f, 0f, 0f);
        public static readonly Vector3 S3 = new Vector3(40f, 0f, 0f);

        public static readonly Color Navy = new Color(0.055f, 0.102f, 0.2f, 0.92f);
        public static readonly Color Blue = new Color(0.184f, 0.435f, 0.878f);
        public static readonly Color Red = new Color(0.824f, 0.275f, 0.235f);
        public static readonly Color Green = new Color(0.247f, 0.639f, 0.302f);
        public static readonly Color Orange = new Color(1f, 0.6f, 0.15f);

        static TMP_FontAsset font;
        static Material paletteMaterial;
        static readonly List<string> buildLog = new List<string>();

        [MenuItem("Tools/Distance And Displacement/2. Build Scene", priority = 2)]
        public static void BuildMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Distance And Displacement", "Exit Play Mode first.", "OK"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void BatchBuild()
        {
            try
            {
                Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
                bool skipPrep = Environment.GetCommandLineArgs().Contains("-ddSkipPrep");
                if (!skipPrep) DDAssetPrep.PrepareAll();
                Build();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Directory.CreateDirectory(WorkPath);
                File.WriteAllText(WorkPath + "/build-error.txt", e.ToString());
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void Build()
        {
            buildLog.Clear();
            DDPalette.Reset();
            DDAssetPrep.EnsurePrepared();
            font = DDAssetPrep.Font();
            Directory.CreateDirectory(GeneratedPath);
            paletteMaterial = Mat("Materials/Ground/M_Palette", Color.white, smooth: 0.08f);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Distance and Displacement").transform;
            var world = Child(root, "World");
            var pathsRoot = Child(root, "Paths");
            var props = Child(root, "Props");
            var gameplay = Child(root, "Gameplay");
            var ui = Child(root, "UI");

            BuildLighting(world);
            var paths = BuildPaths(pathsRoot);
            BuildGround(world, paths);
            BuildPonds(world);
            BuildMountainsAndClouds(world);
            BuildProps(props, paths);
            var game = BuildGameplay(gameplay, paths);
            BuildRig(root, game);
            BuildUi(ui, game);
            BuildData(game);
            WireSignpost(game);
            paletteMaterial.SetTexture("_BaseMap", DDPalette.Save());
            EditorUtility.SetDirty(paletteMaterial);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Log("Saved " + ScenePath);
            CaptureViews(game, WorkPath + "/reference");
            Directory.CreateDirectory(WorkPath);
            File.WriteAllLines(WorkPath + "/build-log.txt", buildLog);
        }

        // ------------------------------------------------------------------ helpers
        public static void Log(string message) { buildLog.Add(message); Debug.Log("[DD build] " + message); }

        public static Transform Child(Transform parent, string name, Vector3? local = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            if (local.HasValue) t.localPosition = local.Value;
            return t;
        }

        public static Mesh SaveMesh(Mesh mesh, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = Path.GetFileNameWithoutExtension(path);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                return existing;
            }
            mesh.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public static string Gen(string name) => GeneratedPath + "/" + name + ".asset";

        /// <summary>Loads or creates a URP material under Assets/DistanceDisplacement/{relative}.mat and sets its look.</summary>
        public static Material Mat(string relative, Color color, float smooth = 0.15f, Texture texture = null, Color? emission = null,
            bool unlit = false, bool transparent = false, bool doubleSided = false, float metallic = 0f, Vector2? tiling = null, int queue = -1)
        {
            string path = Root + "/" + relative + ".mat";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", texture);
            if (tiling.HasValue) m.SetTextureScale("_BaseMap", tiling.Value);
            if (!unlit) { m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metallic); }
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            if (transparent) DDGlbImporter.MakeTransparent(m, color.a); else DDGlbImporter.MakeOpaque(m);
            m.SetFloat("_Cull", doubleSided ? 0f : 2f);
            if (queue > 0) m.renderQueue = queue;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material PaletteMaterial => paletteMaterial;

        public static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material, bool isStatic = true, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        public static TextMeshPro Text(Transform parent, string name, string value, Vector3 local, Vector2 size, float fontSize, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = true, int layer = -1)
        {
            var go = new GameObject(name, typeof(TextMeshPro));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var t = go.GetComponent<TextMeshPro>();
            t.font = font;
            t.text = value;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.rectTransform.sizeDelta = size;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (layer >= 0) go.layer = layer;
            return t;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }
    }
}

