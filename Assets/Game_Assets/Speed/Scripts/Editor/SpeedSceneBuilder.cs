// SpeedSceneBuilder: Tools > Speed > Build Parcel Sort Scene. Idempotent: regenerates Assets/Game_Assets/Speed/Generated/** and the
// contents of Assets/Scenes/Speed.unity only (plus its own materials, prefabs, data and settings under Assets/Game_Assets/Speed),
// then saves the scene. Never touches any other path. Batch: -executeMethod SpeedParcelSort.Editor.SpeedSceneBuilder.BatchBuild
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;

namespace SpeedParcelSort.Editor
{
    public static partial class SpeedSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Speed.unity";
        public const string FbxPath = "Assets/Game_Assets/Speed/conveyor-belt/source/Conveyor Belt.fbx";
        public const string ConveyorTexPath = "Assets/Game_Assets/Speed/conveyor-belt/textures/Conveyor_Belt.png";
        public const string RigPath = "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        public const string GenDir = "Assets/Game_Assets/Speed/Generated";
        public const string PrefabDir = "Assets/Game_Assets/Speed/Prefabs/";
        public const string DataDir = "Assets/Game_Assets/Speed/Data/";
        public const string FontPath = "Assets/Game_Assets/Speed/Fonts/SpeedFont SDF.asset";

        // Tuned layout (user decision B, Phase 0)
        public static readonly Vector3 Eye = new Vector3(0f, 1.58f, -0.15f);
        public const float EyePitch = 10f, EyeFov = 68f;

        static readonly StringBuilder log = new StringBuilder();
        static TMP_FontAsset font;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();
        static SpeedTheme theme;

        public static string ProjectRoot { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); } }

        /// <summary>Work/Speed of the real project (the isolated BuildProject lives in Work/Speed/BuildProject).</summary>
        public static string WorkDir
        {
            get
            {
                string root = ProjectRoot.Replace('\\', '/');
                int i = root.IndexOf("/Work/Speed/BuildProject", StringComparison.OrdinalIgnoreCase);
                string main = i >= 0 ? root.Substring(0, i) : root;
                string w = Path.Combine(main, "Work/Speed");
                Directory.CreateDirectory(w);
                return w;
            }
        }

        [MenuItem("Tools/Speed/Build Parcel Sort Scene", priority = 1)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
            EditorUtility.DisplayDialog("Parcel Sort VR", "Scene built.\n" + ScenePath, "OK");
        }

        [MenuItem("Tools/Speed/Batch Build", priority = 50)]
        public static void BatchBuild()
        {
            try
            {
                Build();
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                File.WriteAllText(Path.Combine(WorkDir, "logs/build-error.txt"), e.ToString());
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        public static void Build()
        {
            log.Length = 0;
            mats.Clear(); meshCache.Clear();
            Note("Build started " + DateTime.Now);
            EnsureFolders();
            if (AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.DeleteAsset(GenDir);
            EnsureFolders();

            SpeedTextureGen.GenerateAll(); Note("textures generated");
            SpeedAudioGen.GenerateAll(); Note("audio generated");
            font = BuildFont(); Note("font " + (font ? font.name : "MISSING"));
            theme = BuildTheme();
            CreateMaterials(); Note("materials " + mats.Count);

            var levels = BuildLevelConfigs();
            var volume = BuildVolumeProfile();
            WriteQuestionsJson();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects()) UnityEngine.Object.DestroyImmediate(root);

            var refs = new SceneRefs { levels = levels };
            BuildLighting(volume);
            BuildEnvironment();
            BuildStation(refs);
            BuildPanels(refs);
            BuildRigs(refs);
            WireGame(refs);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Note("Scene saved " + ScenePath);
            Directory.CreateDirectory(Path.Combine(WorkDir, "logs"));
            File.WriteAllText(Path.Combine(WorkDir, "logs/build.txt"), log.ToString());
        }

        static void Note(string s) { log.AppendLine(s); Debug.Log("[SpeedBuilder] " + s); }

        static void EnsureFolders()
        {
            foreach (var d in new[] { "Assets/Game_Assets/Speed", GenDir, GenDir + "/Meshes", GenDir + "/Textures", "Assets/Game_Assets/Speed/Materials", "Assets/Game_Assets/Speed/Prefabs", "Assets/Game_Assets/Speed/Data", "Assets/Game_Assets/Speed/Settings", "Assets/Game_Assets/Speed/Fonts", "Assets/Game_Assets/Speed/Audio", "Assets/Game_Assets/Speed/Audio/Generated" })
            {
                if (AssetDatabase.IsValidFolder(d)) continue;
                string parent = Path.GetDirectoryName(d).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
            }
        }

        // ---------------- font ----------------
        public const string FontChars = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~\u2022\u2192\u2190\u00D7\u00F7\u2013\u2014\u00B0\u2026\u00B7\u00A0";

        static TMP_FontAsset BuildFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (existing != null) return existing;
            var src = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            var fa = TMP_FontAsset.CreateFontAsset(src, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            fa.name = "SpeedFont SDF";
            string missing;
            fa.TryAddCharacters(FontChars, out missing);
            if (!string.IsNullOrEmpty(missing)) Note("font missing glyphs: " + missing);
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(fa, FontPath);
            fa.material.name = "SpeedFont SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            foreach (var t in fa.atlasTextures) { if (t == null) continue; t.name = "SpeedFont SDF Atlas"; AssetDatabase.AddObjectToAsset(t, fa); }
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        // ---------------- theme / data ----------------
        static SpeedTheme BuildTheme()
        {
            string p = DataDir + "SpeedTheme.asset";
            var t = AssetDatabase.LoadAssetAtPath<SpeedTheme>(p);
            if (t == null) { t = ScriptableObject.CreateInstance<SpeedTheme>(); AssetDatabase.CreateAsset(t, p); }
            return t;
        }

        static LevelConfig[] BuildLevelConfigs()
        {
            var a = new LevelConfig[3];
            for (int i = 0; i < 3; i++)
            {
                string p = DataDir + "LevelConfig_L" + (i + 1) + ".asset";
                var c = AssetDatabase.LoadAssetAtPath<LevelConfig>(p);
                if (c == null) { c = ScriptableObject.CreateInstance<LevelConfig>(); AssetDatabase.CreateAsset(c, p); }
                c.level = i + 1;
                switch (i)
                {
                    case 0:
                        c.title = "Collect 5 Boxes"; c.body = "Speed 4 - 20  (0.4 - 2.0 m/s)   \u2022   5 lives";
                        c.themeColor = theme.l1Blue; c.themeDark = SpeedTheme.Hex(0x002B8A);
                        c.belts = 1; c.colorMode = BeltColorMode.AllBlue; c.bins = new ParcelColor[0];
                        c.duration = 0; c.goal = 5; c.maxMistakes = 0; c.defaultLeft = 0.4f; c.defaultRight = 0.4f; c.seed = 101;
                        break;
                    case 1:
                        c.title = "Collect 8 Boxes"; c.body = "Speed 3 - 15  (0.3 - 1.5 m/s)   \u2022   5 lives";
                        c.themeColor = theme.l2Green; c.themeDark = theme.l2Dark;
                        c.belts = 2; c.colorMode = BeltColorMode.BlueLeftRedRight; c.bins = new[] { ParcelColor.Blue, ParcelColor.Red };
                        c.duration = 0; c.goal = 8; c.maxMistakes = 0; c.defaultLeft = 0.3f; c.defaultRight = 0.3f; c.seed = 202;
                        break;
                    default:
                        c.title = "Collect 12 Boxes"; c.body = "Speed 2 - 10  (0.2 - 1.0 m/s)   \u2022   5 lives";
                        c.themeColor = theme.l3Purple; c.themeDark = theme.l3Dark;
                        c.belts = 2; c.colorMode = BeltColorMode.Mixed; c.bins = new[] { ParcelColor.Blue, ParcelColor.Yellow, ParcelColor.Red, ParcelColor.Green };
                        c.duration = 0; c.goal = 12; c.maxMistakes = 0; c.defaultLeft = 0.2f; c.defaultRight = 0.2f; c.seed = 303;
                        break;
                }
                c.countMissedAsMistake = false;
                c.level3TwoBinMode = false;
                EditorUtility.SetDirty(c);
                a[i] = c;
            }
            return a;
        }

        static void WriteQuestionsJson()
        {
            var sb = new StringBuilder("{\n  \"wordProblems\": [\n");
            for (int i = 0; i < QuestionBank.Words.Length; i++)
            {
                var w = QuestionBank.Words[i];
                sb.Append("    { \"text\": \"" + w.text + "\", \"distance_m\": " + w.d.ToString(System.Globalization.CultureInfo.InvariantCulture) + ", \"time_s\": " + w.t.ToString(System.Globalization.CultureInfo.InvariantCulture) + ", \"answer_mps\": " + SpeedMath.Mps(w.d / w.t) + " }" + (i < QuestionBank.Words.Length - 1 ? "," : "") + "\n");
            }
            sb.Append("  ],\n  \"speeds_mps\": [0.2, 0.4, 0.6, 0.8, 1.0],\n  \"note\": \"Reference copy of QuestionBank.cs (the game reads the C# bank).\"\n}\n");
            File.WriteAllText(DataDir + "Questions.json", sb.ToString());
            AssetDatabase.ImportAsset(DataDir + "Questions.json");
        }

        static VolumeProfile BuildVolumeProfile()
        {
            string p = "Assets/Game_Assets/Speed/Settings/SpeedVolume.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(p) != null) AssetDatabase.DeleteAsset(p);
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, p);
            var bloom = prof.Add<Bloom>(true); bloom.threshold.Override(1.0f); bloom.intensity.Override(0.6f); bloom.scatter.Override(0.6f);
            var vig = prof.Add<Vignette>(true); vig.intensity.Override(0.16f); vig.smoothness.Override(0.4f);
            var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.Override(0.35f); ca.saturation.Override(12f); ca.contrast.Override(4f);
            foreach (var c in prof.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, prof); }
            EditorUtility.SetDirty(prof);
            AssetDatabase.SaveAssets();
            return prof;
        }

        // ---------------- materials ----------------
        static Material M(string key) { Material m; return mats.TryGetValue(key, out m) ? m : null; }

        static void CreateMaterials()
        {
            Func<string, Texture2D> T = SpeedTextureGen.Load;
            var convTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ConveyorTexPath);
            mats["ConveyorFrame"] = SpeedMaterials.Lit("M_ConveyorFrame", Color.white, 0.35f, convTex);
            mats["BeltSurface"] = SpeedMaterials.Lit("M_BeltSurface_Scroll", Color.white, 0.3f, T("T_BeltChevron"));
            mats["Hazard"] = SpeedMaterials.Lit("M_HazardStripe", Color.white, 0.4f, T("T_Hazard"));
            string[] cn = { "Blue", "Red", "Yellow", "Green" };
            int[] baseHex = { 0x1F5BFF, 0xE0262E, 0xFFC21A, 0x2DBE5C };
            int[] tapeHex = { 0x48A2FC, 0xFF6A70, 0xFFE38A, 0x8BE8A8 };
            int[] binHex = { 0x1F5BFF, 0xE0262E, 0xFFC21A, 0x2DBE5C };
            int[] innerHex = { 0x004FEF, 0xCB1C25, 0xF2A500, 0x37A25E };
            string[] shapes = { "Shape_Square", "Shape_Triangle", "Shape_Circle", "Shape_Plus" };
            for (int i = 0; i < 4; i++)
            {
                mats["Parcel" + cn[i]] = SpeedMaterials.Lit("M_Parcel_" + cn[i], SpeedTheme.Hex(baseHex[i]), 0.72f);
                mats["Tape" + cn[i]] = SpeedMaterials.Lit("M_Tape_" + cn[i], SpeedTheme.Hex(tapeHex[i]), 0.8f);
                mats["Icon" + cn[i]] = SpeedMaterials.Decal("M_Icon_" + shapes[i].Substring(6), T(shapes[i]), Color.white);
                mats["Bin" + cn[i]] = SpeedMaterials.Lit("M_Bin_" + cn[i], SpeedTheme.Hex(binHex[i]), 0.55f);
                mats["BinInner" + cn[i]] = SpeedMaterials.Lit("M_BinInner_" + cn[i], SpeedTheme.Hex(innerHex[i]) * 0.7f, 0.3f);
            }
            mats["BinGrey"] = SpeedMaterials.Lit("M_Bin_Grey", SpeedTheme.Hex(0x8C96A8), 0.5f);
            mats["BinInnerGrey"] = SpeedMaterials.Lit("M_BinInner_Grey", SpeedTheme.Hex(0x4A5263), 0.3f);
            mats["Barcode"] = SpeedMaterials.Lit("M_Barcode", Color.white, 0.4f, T("T_Barcode"));
            mats["Hand"] = SpeedMaterials.Lit("M_Hand", SpeedTheme.Hex(0xE3E8F0), 0.35f, null, null, SpeedTheme.Hex(0x29B6FF) * 0.06f);
            mats["Glove"] = SpeedMaterials.Lit("M_Glove", SpeedTheme.Hex(0xF7F8FB), 0.45f);
            mats["Cuff"] = SpeedMaterials.Lit("M_Cuff", SpeedTheme.Hex(0x18181C), 0.35f);
            mats["CuffBand"] = SpeedMaterials.Lit("M_CuffBand", SpeedTheme.Hex(0xFF8A1E), 0.5f, null, null, SpeedTheme.Hex(0xFF8A1E) * 0.25f);
            mats["Rack"] = SpeedMaterials.Lit("M_Rack", SpeedTheme.Hex(0x132D6D), 0.45f, null, null, null, 0.2f);
            mats["RackBeam"] = SpeedMaterials.Lit("M_RackBeam", SpeedTheme.Hex(0xFF8A1E), 0.5f);
            mats["Pallet"] = SpeedMaterials.Lit("M_Pallet", SpeedTheme.Hex(0xB98B57), 0.2f);
            mats["BoxTan"] = SpeedMaterials.Lit("M_BoxTan", SpeedTheme.Hex(0xD7A56B), 0.25f);
            mats["Crate"] = SpeedMaterials.Lit("M_Crate", SpeedTheme.Hex(0xFFC21A), 0.4f);
            mats["CrateOrange"] = SpeedMaterials.Lit("M_CrateOrange", SpeedTheme.Hex(0xFF9F2E), 0.4f);
            mats["Floor"] = SpeedMaterials.Lit("M_Floor", Color.white, 0.82f, T("T_Floor"), new Vector2(12f, 15f));
            mats["Lane"] = SpeedMaterials.Lit("M_Lane", SpeedTheme.Hex(0xFFC21A), 0.6f);
            mats["WindowFrame"] = SpeedMaterials.Lit("M_WindowFrame", SpeedTheme.Hex(0x9AA6B8), 0.4f);
            mats["Wall"] = SpeedMaterials.Lit("M_Wall", SpeedTheme.Hex(0xD9E0EA), 0.3f);
            mats["Ceiling"] = SpeedMaterials.Lit("M_Ceiling", SpeedTheme.Hex(0xB9C3D2), 0.2f);
            mats["Light"] = SpeedMaterials.Lit("M_Emissive_Light", Color.white, 0.5f, null, null, Color.white * 2.4f);
            mats["Skylight"] = SpeedMaterials.Lit("M_Emissive_Skylight", SpeedTheme.Hex(0xCFE3FF), 0.5f, null, null, SpeedTheme.Hex(0xCFE3FF) * 1.4f);
            mats["Sky"] = SpeedMaterials.Unlit("M_Sky", SpeedTheme.Hex(0x8AC4FF) * 1.15f);
            mats["Ground"] = SpeedMaterials.Lit("M_Ground", SpeedTheme.Hex(0xC9D3DE), 0.3f);
            mats["TruckBlue"] = SpeedMaterials.Lit("M_TruckBlue", SpeedTheme.Hex(0x2F6FE0), 0.6f);
            mats["TruckCab"] = SpeedMaterials.Lit("M_TruckCab", SpeedTheme.Hex(0x1F55C0), 0.6f);
            mats["TruckDark"] = SpeedMaterials.Lit("M_TruckDark", SpeedTheme.Hex(0x2B2E3A), 0.3f);
            mats["Tire"] = SpeedMaterials.Lit("M_Tire", SpeedTheme.Hex(0x15161A), 0.2f);
            mats["Steel"] = SpeedMaterials.Lit("M_Steel", SpeedTheme.Hex(0x9AA3B2), 0.7f, null, null, null, 0.6f);
            mats["Pedestal"] = SpeedMaterials.Lit("M_Pedestal", SpeedTheme.Hex(0x2B2E3A), 0.5f);
            mats["ButtonGreen"] = SpeedMaterials.Lit("M_Button_Green", SpeedTheme.Hex(0x22C55E), 0.8f);
            mats["ButtonOrange"] = SpeedMaterials.Lit("M_Button_Orange", SpeedTheme.Hex(0xFF8A1E), 0.8f);
            mats["ButtonKey"] = SpeedMaterials.Lit("M_Button_Key", SpeedTheme.Hex(0x0245C7), 0.7f);
            mats["MissedRed"] = SpeedMaterials.Lit("M_Emissive_MissedRed", SpeedTheme.Hex(0xE0262E), 0.5f, null, null, SpeedTheme.Hex(0xFF2020) * 0.6f);
            mats["Chute"] = SpeedMaterials.Lit("M_Chute", SpeedTheme.Hex(0x3A1418), 0.3f);
            mats["Marker"] = SpeedMaterials.Lit("M_Emissive_Marker", Color.white, 0.5f, null, null, Color.white * 1.2f);
            mats["Sign"] = SpeedMaterials.Lit("M_Sign", SpeedTheme.Hex(0xD9DEE6), 0.4f);
            mats["SignFrame"] = SpeedMaterials.Lit("M_SignFrame", SpeedTheme.Hex(0x7C8696), 0.4f);
            mats["Table"] = SpeedMaterials.Lit("M_Table", SpeedTheme.Hex(0x9AA3B2), 0.5f);
            mats["Outline"] = SpeedMaterials.Outline("M_Outline", SpeedTheme.Hex(0x29B6FF) * 1.6f);
            mats["Fader"] = SpeedMaterials.Transparent("M_Fader", SpeedTheme.Hex(0x021951), true);
            mats["Sparks"] = SpeedMaterials.Particles("M_Sparks");
            mats["Divider"] = SpeedMaterials.Lit("M_Divider", SpeedTheme.Hex(0x1A1C24), 0.4f);
            AssetDatabase.SaveAssets();
        }

        // ---------------- object helpers ----------------
        static GameObject GO(string name, Transform parent, Vector3 localPos, Quaternion? rot = null)
        {
            var g = new GameObject(name);
            if (parent) g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = rot ?? Quaternion.identity;
            return g;
        }

        static MeshRenderer MeshGO(string name, Transform parent, Mesh mesh, Material[] m, Vector3 pos, Quaternion rot, Vector3 scale, bool shadows)
        {
            var g = GO(name, parent, pos, rot);
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterials = m;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
            return r;
        }

        static Mesh Cube { get { return Cached("__cube", () => SpeedProceduralMeshes.Primitive(PrimitiveType.Cube)); } }
        static Mesh Cylinder { get { return Cached("__cyl", () => SpeedProceduralMeshes.Primitive(PrimitiveType.Cylinder)); } }
        static Mesh Sphere { get { return Cached("__sph", () => SpeedProceduralMeshes.Primitive(PrimitiveType.Sphere)); } }
        static Mesh Capsule { get { return Cached("__cap", () => SpeedProceduralMeshes.Primitive(PrimitiveType.Capsule)); } }
        static Mesh Quad { get { return Cached("__quad", () => SpeedProceduralMeshes.Primitive(PrimitiveType.Quad)); } }

        static Mesh Cached(string key, Func<Mesh> make)
        {
            Mesh m;
            if (!meshCache.TryGetValue(key, out m) || m == null) { m = make(); meshCache[key] = m; }
            return m;
        }

        static Mesh Rounded(Vector3 size, float r)
        {
            string key = string.Format(System.Globalization.CultureInfo.InvariantCulture, "RB_{0:0.###}x{1:0.###}x{2:0.###}_r{3:0.###}", size.x, size.y, size.z, r);
            return Cached(key, () => SpeedProceduralMeshes.RoundedBox(key, size, r));
        }

        static MeshRenderer Box(string name, Transform parent, Vector3 center, Vector3 size, Material m, bool collider = false, bool shadows = false, float radius = 0f, Quaternion? rot = null)
        {
            MeshRenderer r = radius > 0f
                ? MeshGO(name, parent, Rounded(size, radius), new[] { m }, center, rot ?? Quaternion.identity, Vector3.one, shadows)
                : MeshGO(name, parent, Cube, new[] { m }, center, rot ?? Quaternion.identity, size, shadows);
            if (collider)
            {
                var bc = r.gameObject.AddComponent<BoxCollider>();
                if (radius > 0f) bc.size = size;
            }
            return r;
        }

        static TextMeshPro Label3D(string name, Transform parent, Vector3 pos, Quaternion rot, string text, float size, Color c, float width = 1f, float height = 0.3f, FontStyles style = FontStyles.Bold)
        {
            var g = GO(name, parent, pos, rot);
            var t = g.AddComponent<TextMeshPro>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = c;
            t.fontStyle = style;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(width, height);
            return t;
        }

        static void SetStaticRecursive(GameObject g)
        {
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }

        static Quaternion FaceEye(Vector3 pos, bool yawOnly = false)
        {
            Vector3 d = pos - new Vector3(0f, 1.6f, 0f);
            if (yawOnly) d.y = 0f;
            return Quaternion.LookRotation(d.normalized, Vector3.up);
        }

        /// <summary>Scene references collected while building, wired into GameManager at the end.</summary>
        sealed class SceneRefs
        {
            public LevelConfig[] levels;
            public Transform station;
            public ConveyorBelt beltCenter, beltLeft, beltRight;
            public GameObject beltCenterRoot, beltLeftRoot, beltRightRoot, divider, markers, binsL1, binsL2, binsL3, practice, pedestalKeys;
            public ParcelPool pool;
            public SortBin practiceBin;
            public Transform practiceSpot;
            public PedestalButton startButton, restartButton;
            public PedestalButton[] speedKeys;
            public SpeedPanel speedPanel;
            public BeltSelector beltSelector;
            public LevelHeader header;
            public TimerBoard timer;
            public ScoreBoard score;
            public QuestionBoard questions;
            public ResultsPanel results;
            public GuideBubble guide;
            public WelcomePanel welcome;
            public GameObject help, countdownRoot, controlStrip;
            public TMP_Text countdown;
            public Camera desktopCamera, xrCamera, referenceCamera;
            public MouseHandInput mouseHand;
            public XRHandInput xrHand;
            public GameObject xrOrigin, desktopRig;
            public ScreenFader[] faders;
            public GameObject speedBarRoot, selectorRoot, headerRoot, timerRoot, scoreRoot, questionRoot, resultsRoot, welcomeRoot, guideRoot;
            public List<PressableButton> controlButtons = new List<PressableButton>();
        }
    }
}