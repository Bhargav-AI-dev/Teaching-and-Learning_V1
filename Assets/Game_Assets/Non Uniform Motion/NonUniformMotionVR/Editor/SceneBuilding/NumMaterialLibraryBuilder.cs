using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Small shared palette of generated URP materials (colours picked from the reference art), the sky, and a
    /// static TextMeshPro font asset generated from the TMP-bundled Liberation Sans.</summary>
    public static class NumMaterialLibraryBuilder
    {
        public static Color Hex(int rgb) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f); }

        public sealed class Palette
        {
            public Material grass, grassLight, grassDark, rock, rockMauve, rockBlue, cliff, sand, water, waterShallow, foam, snow;
            public Material pine, pineLight, pineDark, trunk, cloud, mountainFar, mountainMid, mountainNear;
            public Material trackRed, trackDark, support, supportLight, concrete, wood, woodDark, tunnelDark, stone;
            public Material navy, navyLight, frame, frameLight, yellow, cyan, white, black, dashboard, screen, glove, gloveShade, handle, cartRed;
            public Material zoneBlue, zoneCyan, zoneOrange, zoneGreen, zonePurple, zoneGrey, zoneBrake, ghost, arrow, ray, vignette, fade;
            public Material buttonCap, buttonBezel, buttonRim, buttonShadow;
            public Material graphGrid, graphAxis, graphTrace, graphDot, graphHighlight, callout, cardBody, cardBox, cardBorder, cardDot, glow;
        }

        static Palette palette;
        static TMP_FontAsset font;
        static Material headingMat;

        public static void ResetCache() { palette = null; font = null; headingMat = null; }

        static Material LoadOrCreate(string name, string shaderName)
        {
            NumEditorPaths.EnsureFolder(NumEditorPaths.Materials);
            string path = NumEditorPaths.Materials + "/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader) { name = name }; AssetDatabase.CreateAsset(m, path); }
            else if (m.shader != shader) m.shader = shader;
            return m;
        }

        static void Transparency(Material m, bool on)
        {
            m.SetFloat("_Surface", on ? 1f : 0f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", on ? "Transparent" : "Opaque");
            m.SetFloat("_SrcBlend", on ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
            m.SetFloat("_DstBlend", on ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_SrcBlendAlpha", 1f);
            m.SetFloat("_DstBlendAlpha", on ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", on ? 0f : 1f);
            if (on) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = on ? (int)RenderQueue.Transparent : -1;
        }

        public static Material Lit(string name, Color c, float smooth = 0.1f, float metal = 0f, Color? emission = null)
        {
            var m = LoadOrCreate(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            Transparency(m, false);
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            else m.DisableKeyword("_EMISSION");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Unlit(string name, Color c, bool transparent = false, bool doubleSided = false)
        {
            var m = LoadOrCreate(name, "Universal Render Pipeline/Unlit");
            m.SetColor("_BaseColor", c);
            Transparency(m, transparent);
            m.SetFloat("_Cull", doubleSided ? 0f : 2f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Overlay(string name)
        {
            var m = Unlit(name, new Color(0f, 0f, 0f, 0f), true, true);
            m.SetFloat("_ZTest", (float)CompareFunction.Always);
            m.renderQueue = 4000;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material UIColor(Color c) { return Unlit("NUM_UI_" + ColorUtility.ToHtmlStringRGB(c), c); }

        public static Palette Materials()
        {
            if (palette != null) return palette;
            palette = new Palette
            {
                grass = Lit("NUM_Grass", Hex(0x5EA83A), 0.05f),
                grassLight = Lit("NUM_GrassLight", Hex(0x7DBF45), 0.05f),
                grassDark = Lit("NUM_GrassDark", Hex(0x438A2E), 0.05f),
                rock = Lit("NUM_RockTan", Hex(0xC4A07E), 0.05f),
                rockMauve = Lit("NUM_RockMauve", Hex(0xA98C8C), 0.05f),
                rockBlue = Lit("NUM_RockBlueGrey", Hex(0x8C98AE), 0.05f),
                cliff = Lit("NUM_Cliff", Hex(0xB89474), 0.05f),
                sand = Lit("NUM_Sand", Hex(0xD9BC8A), 0.05f),
                water = Lit("NUM_Water", Hex(0x2C8ED6), 0.85f),
                waterShallow = Lit("NUM_WaterShallow", Hex(0x4CB6E6), 0.8f),
                foam = Lit("NUM_Foam", Hex(0xE8F6FF), 0.4f),
                snow = Lit("NUM_Snow", Hex(0xF2F4F8), 0.2f),
                pine = Lit("NUM_Pine", Hex(0x3A9A3E), 0.05f),
                pineLight = Lit("NUM_PineLight", Hex(0x55B848), 0.05f),
                pineDark = Lit("NUM_PineDark", Hex(0x2A7A33), 0.05f),
                trunk = Lit("NUM_Trunk", Hex(0x6E4526), 0.05f),
                cloud = Lit("NUM_Cloud", Hex(0xFFFFFF), 0.1f, 0f, Hex(0x5E6E80)),
                mountainFar = Lit("NUM_MountainFar", Hex(0x9AA6C6), 0.02f),
                mountainMid = Lit("NUM_MountainMid", Hex(0xA88E98), 0.02f),
                mountainNear = Lit("NUM_MountainNear", Hex(0xB99A82), 0.02f),
                trackRed = Lit("NUM_TrackRed", Hex(0xD42A2A), 0.45f, 0.2f),
                trackDark = Lit("NUM_TrackDarkRed", Hex(0x8C1B1E), 0.35f, 0.2f),
                support = Lit("NUM_SupportSteel", Hex(0x4A4F58), 0.35f, 0.4f),
                supportLight = Lit("NUM_SupportSteelLight", Hex(0x6A707A), 0.35f, 0.4f),
                concrete = Lit("NUM_Concrete", Hex(0x9A9C9E), 0.05f),
                wood = Lit("NUM_Wood", Hex(0xC98A3E), 0.08f),
                woodDark = Lit("NUM_WoodDark", Hex(0x8A5A2B), 0.08f),
                tunnelDark = Unlit("NUM_TunnelDark", Hex(0x15110F)),
                stone = Lit("NUM_Stone", Hex(0x9E948A), 0.05f),
                navy = Unlit("NUM_UI_Navy", Hex(0x162036)),
                navyLight = Unlit("NUM_UI_NavyLight", Hex(0x22314F)),
                frame = Lit("NUM_UI_Frame", Hex(0x6E431E), 0.15f),
                frameLight = Lit("NUM_UI_FrameLight", Hex(0xA0662F), 0.15f),
                yellow = Unlit("NUM_UI_Yellow", Hex(0xFFC928)),
                cyan = Unlit("NUM_UI_Cyan", Hex(0x3FD8F0)),
                white = Lit("NUM_White", Hex(0xF4F4F2), 0.2f),
                black = Lit("NUM_Black", Hex(0x1E2128), 0.3f),
                dashboard = Lit("NUM_Dashboard", Hex(0x262A31), 0.35f),
                screen = Unlit("NUM_Screen", Hex(0x0E1B30)),
                glove = Lit("NUM_Glove", Hex(0xF2F2F2), 0.25f, 0f, Hex(0x6A6A6A)),
                gloveShade = Lit("NUM_GloveShade", Hex(0xD9DCE2), 0.2f),
                handle = Lit("NUM_Handle", Hex(0x2B2E35), 0.45f),
                cartRed = Lit("NUM_CartRed", Hex(0xD9302C), 0.45f, 0.1f),
                zoneBlue = Unlit("NUM_ZoneBlue", Hex(0x3D8BFF)),
                zoneCyan = Unlit("NUM_ZoneCyan", Hex(0x4FE3F5)),
                zoneOrange = Unlit("NUM_ZoneOrange", Hex(0xFF6A2A)),
                zoneGreen = Unlit("NUM_ZoneGreen", Hex(0x39E26A)),
                zonePurple = Unlit("NUM_ZonePurple", Hex(0xD13BE8)),
                zoneGrey = Unlit("NUM_ZoneGrey", Hex(0xB8C0CA)),
                zoneBrake = Unlit("NUM_ZoneBrake", Hex(0xE02424)),
                ghost = Unlit("NUM_GhostMarker", new Color(0.3f, 0.95f, 1f, 0.85f), true, true),
                arrow = Lit("NUM_VelocityArrow", Hex(0x39E26A), 0.3f, 0f, Hex(0x1A6A30)),
                ray = Unlit("NUM_Ray", new Color(1f, 1f, 1f, 0.6f), true),
                vignette = Overlay("NUM_Vignette"),
                fade = Overlay("NUM_Fade"),
                graphGrid = Unlit("NUM_GraphGrid", new Color(0.32f, 0.42f, 0.6f)),
                graphAxis = Unlit("NUM_GraphAxis", Hex(0xF2F4F8)),
                graphTrace = Unlit("NUM_GraphTrace", Hex(0xFFC21A), false, true),
                graphDot = Unlit("NUM_GraphDot", Hex(0xFFFFFF)),
                graphHighlight = Unlit("NUM_GraphHighlight", new Color(0.25f, 0.85f, 0.95f, 0.22f), true),
                callout = Unlit("NUM_Callout", Hex(0xCFEFFF)),
                cardBody = Unlit("NUM_CardBody", new Color(0.07f, 0.09f, 0.14f, 0.92f), true, true),
                cardBox = Unlit("NUM_CardBox", Hex(0x16306E), true, true),
                cardBorder = Unlit("NUM_CardBorder", Hex(0x3D8BFF), true, true),
                cardDot = Unlit("NUM_CardDot", Hex(0xFFFFFF), true, true),
                buttonCap = Lit("NUM_ButtonCap", Color.white, 0.55f, 0.05f),
                buttonBezel = Lit("NUM_ButtonBezel", Hex(0x1A1F2B), 0.6f, 0.3f),
                buttonRim = Unlit("NUM_ButtonRim", Hex(0x8C9EC0)),
                buttonShadow = Unlit("NUM_ButtonShadow", new Color(0f, 0f, 0f, 0.38f), true),
                glow = Unlit("NUM_Glow", new Color(1f, 0.85f, 0.2f, 0.55f), true, true)
            };
            AssetDatabase.SaveAssets();
            return palette;
        }

        public static Material Sky()
        {
            var m = LoadOrCreate("NUM_Sky", "Skybox/Procedural");
            m.SetFloat("_SunDisk", 1f);
            m.SetFloat("_SunSize", 0.035f);
            m.SetFloat("_SunSizeConvergence", 6f);
            m.SetFloat("_AtmosphereThickness", 0.55f);
            m.SetColor("_SkyTint", new Color(0.3f, 0.55f, 1f));
            m.SetColor("_GroundColor", new Color(0.5f, 0.6f, 0.7f));
            m.SetFloat("_Exposure", 1.3f);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static TMP_FontAsset Font()
        {
            if (font != null) return font;
            string path = NumEditorPaths.UI + "/NUM_LiberationSans SDF.asset";
            NumEditorPaths.EnsureFolder(NumEditorPaths.UI);
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null)
            {
                var src = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
                if (src == null) { font = TMP_Settings.defaultFontAsset; return font; }
                var fa = TMP_FontAsset.CreateFontAsset(src, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
                fa.name = "NUM_LiberationSans SDF";
                AssetDatabase.CreateAsset(fa, path);
                fa.atlasTextures[0].name = "NUM_LiberationSans Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                fa.material.name = "NUM_LiberationSans Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                font = fa;
            }
            const string glyphs = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~\u2014\u2013\u2022\u00B7\u00B2\u00B0\u2190\u2192\u2191\u2193\u00D7\u00F7\u2212\u2026\u2018\u2019\u201C\u201D\u2714\u2716\u2248\u2264\u2265\u0394\u2081\u2082\u25B6";
            if (font.atlasPopulationMode != AtlasPopulationMode.Dynamic) font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            font.TryAddCharacters(glyphs, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[Non-Uniform Motion] font is missing glyphs: " + missing);
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(font);
            return font;
        }

        public static Material HeadingMaterial()
        {
            if (headingMat != null) return headingMat;
            var f = Font();
            string path = NumEditorPaths.UI + "/NUM_FontHeading.mat";
            headingMat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (headingMat == null) { headingMat = new Material(f.material) { name = "NUM_FontHeading" }; AssetDatabase.CreateAsset(headingMat, path); }
            headingMat.shader = f.material.shader;
            headingMat.CopyPropertiesFromMaterial(f.material);
            headingMat.EnableKeyword("OUTLINE_ON");
            headingMat.SetFloat("_OutlineWidth", 0.24f);
            headingMat.SetColor("_OutlineColor", new Color(0.05f, 0.07f, 0.14f, 1f));
            headingMat.SetFloat("_FaceDilate", 0.15f);
            EditorUtility.SetDirty(headingMat);
            return headingMat;
        }
    }
}