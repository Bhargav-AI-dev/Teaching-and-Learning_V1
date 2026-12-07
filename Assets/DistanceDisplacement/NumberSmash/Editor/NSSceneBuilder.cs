using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DistanceDisplacement.NumberSmash.Editor
{
    /// <summary>
    /// Builds Number Smash VR into Assets/Scenes/Distance_And_Displacement.unity (same file and GUID, so Build Settings and
    /// VRLaunch keep working). Idempotent: generated meshes, materials, textures and prefabs live under
    /// Assets/DistanceDisplacement/NumberSmash/ and are updated in place; only those assets and that scene are saved
    /// (no global AssetDatabase.SaveAssets).
    /// </summary>
    public static partial class NSSceneBuilder
    {
        public const string Root = "Assets/DistanceDisplacement/NumberSmash";
        public const string ScenePath = "Assets/Scenes/Distance_And_Displacement.unity";
        public const string ModelDir = Root + "/Art/Models";
        public const string MaterialDir = Root + "/Art/Materials";
        public const string TextureDir = Root + "/Art/Textures";
        public const string TargetPrefabDir = Root + "/Prefabs/Targets";
        public const string EnvironmentPrefabDir = Root + "/Prefabs/Environment";
        public const string XRPrefabDir = Root + "/Prefabs/XR";
        public const string DataDir = Root + "/Data";
        public const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        /// <summary>Built-in "Ignore Raycast" layer: windows live here so UI/teleport rays never hit them (no new layers added).</summary>
        public const int GlassLayer = 2;
        /// <summary>Built-in "UI" layer for world-space canvases.</summary>
        public const int UiLayer = 5;

        static readonly List<Object> touchedAssets = new List<Object>();
        /// <summary>Every asset path this build wrote; anything else in the generated folders is stale and gets deleted.</summary>
        static readonly HashSet<string> generatedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static readonly string[] GeneratedDirs = { ModelDir, MaterialDir, TextureDir, TargetPrefabDir, EnvironmentPrefabDir, XRPrefabDir };
        static readonly List<string> log = new List<string>();
        static TMP_FontAsset font;

        [MenuItem("Tools/Distance And Displacement/Number Smash/Build Scene", priority = 10)]
        public static void BuildMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Number Smash", "Exit Play Mode before building the scene.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                Build();
                var report = NSValidation.Run(false);
                EditorUtility.DisplayDialog("Number Smash", "Scene built and saved:\n" + ScenePath + "\n\n" + report.Summary, "OK");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Number Smash", "Build failed: " + e.Message + "\nSee the Console for details. Nothing outside the feature folder was saved.", "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>
        /// Batchmode entry: Unity.exe -batchmode -nographics -projectPath P
        ///   -executeMethod DistanceDisplacement.NumberSmash.Editor.NSSceneBuilder.BuildFromCommandLine -logFile L -quit
        /// No dialogs; exits non-zero when the build or the validation fails.
        /// </summary>
        public static void BuildFromCommandLine()
        {
            int code = 0;
            try
            {
                Build();
                var report = NSValidation.Run(true);
                Debug.Log("[Number Smash build] BUILD OK. Validation " + report.Summary);
                if (!report.Ok) code = 2;
            }
            catch (Exception e)
            {
                Debug.LogError("[Number Smash build] BUILD FAILED: " + e);
                code = 1;
            }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        public static void Build()
        {
            touchedAssets.Clear();
            generatedPaths.Clear();
            log.Clear();
            ShowProgress("Preparing folders", 0.02f);
            EnsureFolder(ModelDir);
            EnsureFolder(MaterialDir);
            EnsureFolder(TextureDir);
            EnsureFolder(TargetPrefabDir);
            EnsureFolder(EnvironmentPrefabDir);
            EnsureFolder(XRPrefabDir);
            EnsureFolder(DataDir);

            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null) font = TMP_Settings.defaultFontAsset;
            if (font == null) throw new InvalidOperationException("No TextMeshPro font found (expected " + FontPath + ").");

            // open (and clear) the target scene first, so temporary prefab-building objects never touch another open scene
            ShowProgress("Opening scene", 0.1f);
            var scene = OpenTargetScene();

            ShowProgress("Generating art", 0.2f);
            BuildArt();

            ShowProgress("Building scene", 0.4f);
            var root = new GameObject("NumberSmash_Root").transform;
            var refs = new SceneRefs();
            refs.xrParent = Child(root, "XR_Origin");
            refs.systems = Child(root, "Systems");
            refs.arena = Child(root, "Arena");
            refs.stationsRoot = Child(root, "Stations");
            refs.evidence = Child(root, "Evidence");
            refs.environment = Child(root, "Environment");
            refs.ui = Child(root, "UI");
            refs.lighting = Child(root, "Lighting");

            BuildLighting(refs);
            ShowProgress("Arena", 0.45f);
            BuildArena(refs);
            BuildEnvironment(refs);
            ShowProgress("Stations", 0.55f);
            BuildStations(refs);
            ShowProgress("XR rig", 0.65f);
            BuildRig(refs);
            ShowProgress("Systems", 0.75f);
            BuildSystems(refs);
            BuildEvidence(refs);
            ShowProgress("UI", 0.85f);
            BuildUi(refs);
            WireManager(refs);

            // version stamp: lets the editor hook and the runtime detect a scene generated by an older builder
            var stampGo = new GameObject("NS Scene Version");
            stampGo.transform.SetParent(root, false);
            var stamp = stampGo.AddComponent<NSSceneVersion>();
            stamp.builtVersion = NSSceneVersion.Current;
            stamp.sourceHash = NSSceneAutoRebuild.LoadedSourceHash;
            Log("Stamped scene version v" + stamp.builtVersion + " (sources " + stamp.sourceHash + ").");

            ShowProgress("Saving", 0.95f);
            SaveTouchedAssets();
            DeleteStaleGeneratedAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save " + ScenePath);
            Log("Saved " + ScenePath);
            foreach (var line in log) Debug.Log("[Number Smash build] " + line);
        }

        static Scene OpenTargetScene()
        {
            Scene scene;
            if (File.Exists(ScenePath))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                foreach (var go in scene.GetRootGameObjects()) Object.DestroyImmediate(go);
                Log("Cleared existing scene contents (file and GUID kept).");
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Log("Scene file missing: creating a new one at " + ScenePath);
            }
            SceneManager.SetActiveScene(scene);
            return scene;
        }

        // ------------------------------------------------------------------ write guards and saving
        static void AssertInRoot(string path)
        {
            string p = path.Replace('\\', '/');
            if (p.Contains("..") || !p.StartsWith(Root + "/", StringComparison.Ordinal))
                throw new InvalidOperationException("Refusing to write outside " + Root + ": " + path);
            if (!p.EndsWith("/x", StringComparison.Ordinal)) generatedPaths.Add(p);   // "/x" = folder probe from EnsureFolder
        }

        /// <summary>
        /// Deletes assets in the generated folders that this build did not write (e.g. PF_NS_SmashPad, NS_SmashPadSphere,
        /// old boundary and tile meshes), so nothing from an older layout can linger or be referenced.
        /// </summary>
        static void DeleteStaleGeneratedAssets()
        {
            if (generatedPaths.Count == 0) return;
            foreach (var dir in GeneratedDirs)
            {
                if (!AssetDatabase.IsValidFolder(dir)) continue;
                foreach (var guid in AssetDatabase.FindAssets("", new[] { dir }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) continue;
                    if (generatedPaths.Contains(path)) continue;
                    AssertInRoot(path);
                    generatedPaths.Remove(path);
                    if (AssetDatabase.DeleteAsset(path)) Log("Deleted stale generated asset " + path);
                }
            }
        }

        static void EnsureFolder(string path)
        {
            AssertInRoot(path + "/x");
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void MarkTouched(Object asset)
        {
            if (asset == null) return;
            EditorUtility.SetDirty(asset);
            if (!touchedAssets.Contains(asset)) touchedAssets.Add(asset);
        }

        /// <summary>Saves only the assets this builder created or changed (never unrelated dirty assets).</summary>
        static void SaveTouchedAssets()
        {
            foreach (var a in touchedAssets)
            {
                if (a == null) continue;
                string path = AssetDatabase.GetAssetPath(a);
                if (string.IsNullOrEmpty(path)) continue;
                AssertInRoot(path);
                AssetDatabase.SaveAssetIfDirty(a);
            }
        }

        static void ShowProgress(string what, float p) { EditorUtility.DisplayProgressBar("Number Smash: Build Scene", what, p); }
        static void Log(string s) { log.Add(s); }

        // ------------------------------------------------------------------ generic helpers
        internal static Transform Child(Transform parent, string name, Vector3? local = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            if (local.HasValue) t.localPosition = local.Value;
            return t;
        }

        internal static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material mat, bool shadows = false, bool isStatic = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = shadows || isStatic;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        internal static TextMeshPro Text3D(Transform parent, string name, string text, Vector3 local, Vector2 size, float fontSize, Color color, bool bold = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var t = go.AddComponent<TextMeshPro>();
            t.font = font;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.rectTransform.sizeDelta = size;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) { mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; }
            return t;
        }

        internal static void SetLayerRecursive(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        /// <summary>Scene object references collected while building, wired into NSGameManager at the end.</summary>
        sealed class SceneRefs
        {
            public Transform xrParent, systems, arena, stationsRoot, evidence, environment, ui, lighting;
            public Light sun;
            public NSXRBootstrap xr;
            public Camera eye;
            public NSStation[] stations = new NSStation[NSTrackGeometry.StationCount];
            public NSControllerStrikeSensor leftSensor, rightSensor;
            public NSPortal portal;
            public NSGameManager manager;
            public NSGuidedLocomotion locomotion;
            public NSRouteGuide routeGuide;
            public NSShardPool shards;
            public NSHapticFeedback haptics;
            public NSAudioBank audio;
            public NSComfortOptions comfort;
            public NSComfortVignette vignette;
            public NSFade fade;
            public NSTrailView trail;
            public NSDisplacementView displacement;
            public NSLazyFollow uiFollow;
            public NSHUD hud;
            public NSMissionPanel mission;
            public NSDialog dialog;
            public NSPauseMenu pause;
            public NSInfoBoard infoBoard;
            public NSKiosk kiosk;
            public NSInstructionPopup instructions;
            public NSWristDisplay wrist;
            public NSConfetti confetti;
            public NSDesktopControls desktop;
        }
    }
}
