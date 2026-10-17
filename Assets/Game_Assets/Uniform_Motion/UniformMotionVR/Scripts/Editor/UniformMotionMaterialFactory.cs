using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>New URP materials (solid low-poly palette, translucent prediction/reveal/ghost states, dashed guide),
    /// URP copies of the legacy environment materials (originals untouched) and the static TextMeshPro font.</summary>
    public static class UniformMotionMaterialFactory
    {
        public static string MaterialsFolder => UniformMotionSourceAssetCatalog.Generated + "/Materials";
        public static string EnvMaterialsFolder => MaterialsFolder + "/Environment";
        public static string FontPath => UniformMotionSourceAssetCatalog.Generated + "/Fonts/UM_LiberationSans.asset";
        const string SourceFont = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

        static TMP_FontAsset font;
        static Material headingMaterial;
        static readonly Dictionary<Material, Material> EnvRemap = new Dictionary<Material, Material>();
        static Palette palette;

        public static void ResetCaches() { font = null; headingMaterial = null; EnvRemap.Clear(); palette = null; }

        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static Color Hex(int rgb) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f); }

        static Material LoadOrCreate(string folder, string name, string shaderName)
        {
            EnsureFolder(folder);
            string path = folder + "/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader) { name = name }; AssetDatabase.CreateAsset(m, path); }
            else if (m.shader != shader) m.shader = shader;
            return m;
        }

        public static Material Lit(string name, Color color, float smoothness = 0.15f, float metallic = 0f, Color? emission = null)
        {
            var m = LoadOrCreate(MaterialsFolder, name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            SetTransparency(m, false);
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            else m.DisableKeyword("_EMISSION");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Unlit(string name, Color color, bool transparent = false, Texture texture = null, Vector2? tiling = null)
        {
            var m = LoadOrCreate(MaterialsFolder, name, "Universal Render Pipeline/Unlit");
            m.SetColor("_BaseColor", color);
            if (texture != null) { m.SetTexture("_BaseMap", texture); m.SetTextureScale("_BaseMap", tiling ?? Vector2.one); }
            SetTransparency(m, transparent);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material TransparentLit(string name, Color color, float smoothness = 0.4f, Color? emission = null)
        {
            var m = LoadOrCreate(MaterialsFolder, name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            SetTransparency(m, true);
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); }
            else m.DisableKeyword("_EMISSION");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void SetTransparency(Material m, bool transparent)
        {
            m.SetFloat("_Surface", transparent ? 1f : 0f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
            m.SetFloat("_SrcBlend", transparent ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
            m.SetFloat("_DstBlend", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_SrcBlendAlpha", 1f);
            m.SetFloat("_DstBlendAlpha", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", transparent ? 0f : 1f);
            if (transparent) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = transparent ? (int)RenderQueue.Transparent : -1;
        }

        public static Material Textured(string name, Texture2D baseMap, Texture2D normalMap, Color tint, float smoothness)
        {
            var m = Lit(name, tint, smoothness);
            m.SetTexture("_BaseMap", baseMap);
            if (normalMap != null) { m.SetTexture("_BumpMap", normalMap); m.EnableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Sky()
        {
            var m = LoadOrCreate(MaterialsFolder, "UM_Sky", "Skybox/Procedural");
            m.SetFloat("_SunDisk", 1f);
            m.SetFloat("_SunSize", 0.03f);
            m.SetFloat("_AtmosphereThickness", 0.62f);
            m.SetColor("_SkyTint", new Color(0.36f, 0.6f, 1f));
            m.SetColor("_GroundColor", new Color(0.55f, 0.62f, 0.7f));
            m.SetFloat("_Exposure", 1.35f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Dash texture for the straight launch guide (white dash, transparent gap).</summary>
        public static Texture2D DashTexture()
        {
            string path = UniformMotionSourceAssetCatalog.Generated + "/Textures/UM_Dash.asset";
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) return tex;
            tex = new Texture2D(32, 4, TextureFormat.RGBA32, false) { name = "UM_Dash", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            for (int x = 0; x < 32; x++) for (int y = 0; y < 4; y++) tex.SetPixel(x, y, x < 19 ? Color.white : new Color(1f, 1f, 1f, 0f));
            tex.Apply();
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        // ------------------------------------------------------------------ palette

        public sealed class Palette
        {
            public Material wood, woodDark, woodLight, plankA, plankB, frame, frameLight, navy, navyLight, white, black, red, targetWhite, yellow, cyan;
            public Material water, sand, metal, rope, flag, mountainFar, mountainFar2, glove, controller, controllerAccent, lampIdle, lampReady, cliff;
            public Material prediction, reveal, ghost, footprint, guideObserved, guidePrediction, ray, graphTarget, graphBall, graphAxis, graphMarker, graphCorrect;
            public Material level1, level2, level3, badgeBlue, badgeOrange, badgeGreen, badgeRed, hitGlow, activePointer, socketGlow, rackCup, crate, barrel, barrelBand;
        }

        public static Palette Materials()
        {
            if (palette != null) return palette;
            var dash = DashTexture();
            palette = new Palette
            {
                wood = Lit("UM_Wood", Hex(0xA4652F), 0.1f),
                woodDark = Lit("UM_WoodDark", Hex(0x6B3F1D), 0.08f),
                woodLight = Lit("UM_WoodLight", Hex(0xCB8C4C), 0.1f),
                plankA = Lit("UM_PlankA", Hex(0xC07E3F), 0.1f),
                plankB = Lit("UM_PlankB", Hex(0xA96B33), 0.1f),
                frame = Unlit("UM_UI_Frame", Hex(0x6E431E)),
                frameLight = Unlit("UM_UI_FrameLight", Hex(0xA0662F)),
                navy = Unlit("UM_UI_Navy", Hex(0x17223F)),
                navyLight = Unlit("UM_UI_NavyLight", Hex(0x22335E)),
                white = Lit("UM_White", Hex(0xF4F2EC), 0.2f),
                black = Lit("UM_Black", Hex(0x22252B), 0.2f),
                red = Lit("UM_TargetRed", Hex(0xE0302A), 0.25f),
                targetWhite = Lit("UM_TargetWhite", Hex(0xF7F4EE), 0.25f),
                yellow = Unlit("UM_Yellow", Hex(0xFFC928)),
                cyan = Unlit("UM_Cyan", Hex(0x3FD8F0)),
                water = Lit("UM_Water", Hex(0x1C7BC2), 0.9f),
                sand = Lit("UM_Sand", Hex(0xE2A866), 0.05f),
                cliff = Lit("UM_Cliff", Hex(0xD07A3A), 0.05f),
                metal = Lit("UM_Metal", Hex(0x8F99A6), 0.5f, 0.6f),
                rope = Lit("UM_Rope", Hex(0xD7BE86), 0.05f),
                flag = Lit("UM_FlagRed", Hex(0xD3302B), 0.15f),
                mountainFar = Lit("UM_MountainFar", Hex(0x8C7BB5), 0.02f),
                mountainFar2 = Lit("UM_MountainFar2", Hex(0x7088C4), 0.02f),
                glove = Lit("UM_Glove", Hex(0xF3F3F1), 0.3f, 0f, Hex(0x8A8A88)),
                controller = Lit("UM_Controller", Hex(0x2A2D34), 0.4f),
                controllerAccent = Lit("UM_ControllerAccent", Hex(0x4A505E), 0.4f),
                lampIdle = Lit("UM_LampIdle", Hex(0x5A2A20), 0.4f),
                lampReady = Lit("UM_LampReady", Hex(0x2EE26A), 0.4f, 0f, Hex(0x2EE26A) * 1.6f),
                prediction = TransparentLit("UM_PredictionTarget", new Color(1f, 0.83f, 0.18f, 0.42f), 0.3f, new Color(0.45f, 0.36f, 0.05f)),
                reveal = TransparentLit("UM_RevealTarget", new Color(0.22f, 0.92f, 0.42f, 0.5f), 0.3f, new Color(0.05f, 0.4f, 0.12f)),
                ghost = TransparentLit("UM_GhostTarget", new Color(0.3f, 0.86f, 1f, 0.32f), 0.3f, new Color(0.05f, 0.3f, 0.4f)),
                footprint = TransparentLit("UM_Footprint", new Color(0.3f, 0.86f, 1f, 0.28f), 0.3f),
                guideObserved = Unlit("UM_GuideCyan", new Color(0.25f, 0.85f, 0.95f, 0.95f), true, dash, new Vector2(2f, 1f)),
                guidePrediction = Unlit("UM_GuideYellow", new Color(1f, 0.82f, 0.2f, 0.95f), true, dash, new Vector2(2f, 1f)),
                ray = Unlit("UM_Ray", new Color(1f, 1f, 1f, 0.6f), true),
                graphTarget = Unlit("UM_GraphTarget", Hex(0x3FD8F0)),
                graphBall = Unlit("UM_GraphBall", Hex(0xFFC928)),
                graphAxis = Unlit("UM_GraphAxis", Hex(0xC9D3E6)),
                graphMarker = Unlit("UM_GraphMarker", Hex(0xFFC928)),
                graphCorrect = Unlit("UM_GraphCorrect", Hex(0x38E070)),
                level1 = Unlit("UM_Level1Blue", Hex(0x1E88E5)),
                level2 = Unlit("UM_Level2Orange", Hex(0xF28C1E)),
                level3 = Unlit("UM_Level3Green", Hex(0x2DB84B)),
                badgeBlue = Unlit("UM_BadgeBlue", Hex(0x1E7FE0)),
                badgeOrange = Unlit("UM_BadgeOrange", Hex(0xF39A1E)),
                badgeGreen = Unlit("UM_BadgeGreen", Hex(0x32B54A)),
                badgeRed = Unlit("UM_BadgeRed", Hex(0xE5372C)),
                hitGlow = TransparentLit("UM_HitGlow", new Color(1f, 0.9f, 0.3f, 0.55f), 0.2f, new Color(1f, 0.8f, 0.2f) * 1.5f),
                activePointer = Lit("UM_ActivePointer", Hex(0xFFC928), 0.3f, 0f, Hex(0xFFC928) * 0.6f),
                socketGlow = TransparentLit("UM_SocketGlow", new Color(0.3f, 1f, 0.55f, 0.4f), 0.2f, new Color(0.1f, 0.6f, 0.2f)),
                rackCup = Lit("UM_RackCup", Hex(0x4A2D16), 0.1f),
                crate = Lit("UM_Crate", Hex(0xB9783A), 0.08f),
                barrel = Lit("UM_Barrel", Hex(0x8F5426), 0.1f),
                barrelBand = Lit("UM_BarrelBand", Hex(0x3B3B40), 0.4f, 0.5f)
            };
            return palette;
        }

        public static Material UIColor(Color c)
        {
            return Unlit("UM_UI_" + ColorUtility.ToHtmlStringRGB(c), c);
        }

        public static Material[] BallMaterials(UniformMotionLevelId level)
        {
            Color c = level == UniformMotionLevelId.Level1StationaryTargets ? Hex(0xE2352B) : level == UniformMotionLevelId.Level2ConstantVelocity ? Hex(0x2463D8) : Hex(0xF5C518);
            float[] shades = { 1f, 0.8f, 1.1f, 0.9f };
            var mats = new Material[4];
            for (int i = 0; i < 4; i++)
            {
                Color s = new Color(Mathf.Clamp01(c.r * shades[i]), Mathf.Clamp01(c.g * shades[i]), Mathf.Clamp01(c.b * shades[i]));
                mats[i] = Lit("UM_Ball_L" + level.Number() + "_" + i, s, 0.35f);
            }
            return mats;
        }

        // ------------------------------------------------------------------ legacy environment materials -> URP copies

        /// <summary>Returns a new URP/Lit copy of a legacy Standard material (same colour/texture); the original is not modified.</summary>
        public static Material EnvironmentCopy(Material legacy)
        {
            if (legacy == null) return Materials().wood;
            if (EnvRemap.TryGetValue(legacy, out var m) && m != null) return m;
            m = LoadOrCreate(EnvMaterialsFolder, "UM_Env_" + legacy.name.Replace('.', '_'), "Universal Render Pipeline/Lit");
            Color c = legacy.HasProperty("_Color") ? legacy.color : Color.white;
            m.SetColor("_BaseColor", c);
            if (legacy.HasProperty("_MainTex") && legacy.mainTexture != null) m.SetTexture("_BaseMap", legacy.mainTexture);
            m.SetFloat("_Smoothness", 0.05f);
            m.SetFloat("_Metallic", 0f);
            SetTransparency(m, false);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            EnvRemap[legacy] = m;
            return m;
        }

        public static string RemapReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine("legacy material (Standard, untouched) -> new URP/Lit copy");
            foreach (var kv in EnvRemap) sb.AppendLine(AssetDatabase.GetAssetPath(kv.Key) + " -> " + AssetDatabase.GetAssetPath(kv.Value) + "  colour #" + ColorUtility.ToHtmlStringRGB(kv.Value.GetColor("_BaseColor")));
            return sb.ToString();
        }

        // ------------------------------------------------------------------ font

        public static TMP_FontAsset Font()
        {
            if (font != null) return font;
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>(SourceFont);
                if (source == null) { font = TMP_Settings.defaultFontAsset; return font; }
                EnsureFolder(Path.GetDirectoryName(FontPath).Replace('\\', '/'));
                var fa = TMP_FontAsset.CreateFontAsset(source, 72, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
                fa.name = "UM_LiberationSans";
                AssetDatabase.CreateAsset(fa, FontPath);
                fa.atlasTextures[0].name = "UM_LiberationSans Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                fa.material.name = "UM_LiberationSans Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                font = fa;
            }
            const string glyphs = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~\u2014\u2013\u2022\u00B7\u00B2\u2190\u2192\u2191\u2193\u00D7\u00F7\u2212\u2026\u2019\u201C\u201D\u2714\u2248\u2192\u2264\u2265\u25B6\u25C0\u25BC";
            if (font.atlasPopulationMode != AtlasPopulationMode.Dynamic) font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            font.TryAddCharacters(glyphs, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[Uniform Motion VR] Font is missing glyphs: " + missing);
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(font);
            return font;
        }

        /// <summary>Heading material: same atlas with a dark outline (bold reference-style titles).</summary>
        public static Material HeadingMaterial()
        {
            if (headingMaterial != null) return headingMaterial;
            var f = Font();
            string path = MaterialsFolder + "/UM_FontHeading.mat";
            headingMaterial = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (headingMaterial == null)
            {
                EnsureFolder(MaterialsFolder);
                headingMaterial = new Material(f.material) { name = "UM_FontHeading" };
                AssetDatabase.CreateAsset(headingMaterial, path);
            }
            headingMaterial.shader = f.material.shader;
            headingMaterial.CopyPropertiesFromMaterial(f.material);
            headingMaterial.EnableKeyword("OUTLINE_ON");
            headingMaterial.SetFloat("_OutlineWidth", 0.22f);
            headingMaterial.SetColor("_OutlineColor", new Color(0.06f, 0.08f, 0.16f, 1f));
            headingMaterial.SetFloat("_FaceDilate", 0.12f);
            EditorUtility.SetDirty(headingMaterial);
            return headingMaterial;
        }
    }
}