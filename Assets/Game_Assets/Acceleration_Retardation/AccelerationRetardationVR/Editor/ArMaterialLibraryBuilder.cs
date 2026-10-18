using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>
    /// Generated solid-colour URP materials (SRP Batcher compatible), skyboxes, a soft particle texture and a static
    /// TextMeshPro font asset. Everything is created under Art/Generated and refreshed idempotently.
    /// </summary>
    public static class ArMaterialLibraryBuilder
    {
        public static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }

        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static TMP_FontAsset font;
        static Texture2D softCircle;

        public static void ResetCache() { cache.Clear(); font = null; softCircle = null; }

        static Material LoadOrCreate(string name, string shaderName)
        {
            ArEditorPaths.EnsureFolder(ArEditorPaths.Materials);
            string path = ArEditorPaths.Materials + "/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException("shader not found: " + shaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader) { name = name }; AssetDatabase.CreateAsset(m, path); }
            else if (m.shader != shader) m.shader = shader;
            return m;
        }

        static void SetTransparent(Material m, bool on, bool additive = false)
        {
            m.SetFloat("_Surface", on ? 1f : 0f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetOverrideTag("RenderType", on ? "Transparent" : "Opaque");
            m.SetFloat("_SrcBlend", on ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
            m.SetFloat("_DstBlend", on ? (additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha) : (float)BlendMode.Zero);
            m.SetFloat("_SrcBlendAlpha", 1f);
            m.SetFloat("_DstBlendAlpha", on ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", on ? 0f : 1f);
            if (on) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = on ? (int)RenderQueue.Transparent : -1;
        }

        public static Material Lit(string name, Color c, float smooth = 0.15f, float metal = 0f, Color? emission = null, bool doubleSided = false)
        {
            Material cached;
            if (cache.TryGetValue(name, out cached) && cached != null) return cached;
            var m = LoadOrCreate(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Cull", doubleSided ? 0f : 2f);
            SetTransparent(m, false);
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            else m.DisableKeyword("_EMISSION");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            cache[name] = m;
            return m;
        }

        public static Material Unlit(string name, Color c, bool transparent = false, bool doubleSided = false)
        {
            Material cached;
            if (cache.TryGetValue(name, out cached) && cached != null) return cached;
            var m = LoadOrCreate(name, "Universal Render Pipeline/Unlit");
            m.SetColor("_BaseColor", c);
            SetTransparent(m, transparent);
            m.SetFloat("_Cull", doubleSided ? 0f : 2f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            cache[name] = m;
            return m;
        }

        public static Material TransparentLit(string name, Color c, float smooth)
        {
            Material cached;
            if (cache.TryGetValue(name, out cached) && cached != null) return cached;
            var m = LoadOrCreate(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0.1f);
            SetTransparent(m, true);
            EditorUtility.SetDirty(m);
            cache[name] = m;
            return m;
        }

        public static Material Overlay(string name)
        {
            Material cached;
            if (cache.TryGetValue(name, out cached) && cached != null) return cached;
            var m = Unlit(name, new Color(0f, 0f, 0f, 0f), true, true);
            m.SetFloat("_ZTest", (float)CompareFunction.Always);
            m.renderQueue = 4000;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Particle(string name, Color tint, bool additive)
        {
            Material cached;
            if (cache.TryGetValue(name, out cached) && cached != null) return cached;
            var m = LoadOrCreate(name, "Universal Render Pipeline/Particles/Unlit");
            m.SetColor("_BaseColor", tint);
            var tex = SoftCircle();
            m.SetTexture("_BaseMap", tex);
            SetTransparent(m, true, additive);
            m.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(m);
            cache[name] = m;
            return m;
        }

        /// <summary>Procedurally generated soft round particle texture.</summary>
        public static Texture2D SoftCircle()
        {
            if (softCircle != null) return softCircle;
            ArEditorPaths.EnsureFolder(ArEditorPaths.Textures);
            string path = ArEditorPaths.Textures + "/ArSoftCircle.asset";
            softCircle = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (softCircle != null) return softCircle;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "ArSoftCircle", wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels(px);
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, path);
            softCircle = tex;
            return tex;
        }

        /// <summary>Named palette lookup. Unknown names throw so a typo fails the build instead of showing pink.</summary>
        public static Material M(string key)
        {
            switch (key)
            {
                case "ground": return Lit("Ar_Ground", Hex(0x7FA64A), 0.05f);
                case "groundField": return Lit("Ar_GroundField", Hex(0x93A858), 0.05f);
                case "dirt": return Lit("Ar_Dirt", Hex(0xB59A6B), 0.05f);
                case "mountainFar": return Lit("Ar_MountainFar", Hex(0xB48A98), 0.02f);
                case "mountainMid": return Lit("Ar_MountainMid", Hex(0xC27C66), 0.02f);
                case "mountainNear": return Lit("Ar_MountainNear", Hex(0xA8674F), 0.02f);
                case "pine": return Lit("Ar_Pine", Hex(0x2F8240), 0.05f);
                case "pineDark": return Lit("Ar_PineDark", Hex(0x236B35), 0.05f);
                case "trunk": return Lit("Ar_Trunk", Hex(0x6B4426), 0.05f);
                case "cloud": return Lit("Ar_Cloud", Hex(0xFFFFFF), 0.1f, 0f, Hex(0x707A88));
                case "concrete": return Lit("Ar_Concrete", Hex(0xA9A9A6), 0.1f);
                case "concreteDark": return Lit("Ar_ConcreteDark", Hex(0x6F7276), 0.1f);
                case "hazardYellow": return Lit("Ar_HazardYellow", Hex(0xF2C21B), 0.2f);
                case "hazardBlack": return Lit("Ar_HazardBlack", Hex(0x1C1E22), 0.2f);
                case "padGreen": return Lit("Ar_PadGreen", Hex(0x2F7A4B), 0.2f);
                case "padWhite": return Lit("Ar_PadWhite", Hex(0xF1F1EC), 0.2f);
                case "fenceWood": return Lit("Ar_FenceWood", Hex(0xC9893A), 0.08f);
                case "steelDark": return Lit("Ar_SteelDark", Hex(0x4A4F58), 0.4f, 0.5f);
                case "rktWhite": return Lit("ArRkt_White", Hex(0xF2F2F0), 0.45f);
                case "rktCryo": return Lit("ArRkt_Cryo", Hex(0xDCE6EE), 0.4f);
                case "rktCharcoal": return Lit("ArRkt_Charcoal", Hex(0x2A2D33), 0.35f, 0.2f);
                case "rktSteel": return Lit("ArRkt_Steel", Hex(0x9AA0A8), 0.5f, 0.6f);
                case "rktRed": return Lit("ArRkt_Red", Hex(0xD6281F), 0.5f);
                case "rktNoseRed": return Lit("ArRkt_NoseRed", Hex(0xE02A1E), 0.55f);
                case "rktYellow": return Lit("ArRkt_Yellow", Hex(0xEDB81C), 0.4f);
                case "rktGlass": return TransparentLit("ArRkt_Glass", new Color(0.24f, 0.4f, 0.55f, 0.55f), 0.8f);
                case "rktGlow": return Unlit("ArRkt_Glow", Hex(0xFFB347));
                case "conOrange": return Lit("ArCon_Orange", Hex(0xF0661A), 0.3f, 0.05f);
                case "conOrangeDark": return Lit("ArCon_OrangeDark", Hex(0xB6470E), 0.3f, 0.05f);
                case "conDark": return Lit("ArCon_Dark", Hex(0x252830), 0.35f, 0.2f);
                case "conSteel": return Lit("ArCon_Steel", Hex(0x7D8590), 0.5f, 0.6f);
                case "conBlack": return Lit("ArCon_Black", Hex(0x16181C), 0.45f, 0.1f);
                case "conRed": return Lit("ArCon_Red", Hex(0xD92A22), 0.55f, 0.05f);
                case "conYellow": return Lit("ArCon_Yellow", Hex(0xF7C41B), 0.3f);
                case "conScreen": return Unlit("ArCon_Screen", Hex(0x0B1730));
                case "glove": return Lit("ArCon_Glove", Hex(0xF6F6F6), 0.3f, 0f, Hex(0x505050));
                case "gloveShade": return Lit("ArCon_GloveShade", Hex(0xD7DBE4), 0.25f);
                case "gloveCuff": return Lit("ArCon_GloveCuff", Hex(0xE8611F), 0.3f);
                case "uiNavy": return Unlit("ArUi_Navy", Hex(0x0E1A34));
                case "uiNavyLight": return Unlit("ArUi_NavyLight", Hex(0x1B2C52));
                case "uiFrame": return Lit("ArUi_Frame", Hex(0x7A4A22), 0.2f);
                case "uiFrameOrange": return Lit("ArUi_FrameOrange", Hex(0xE8761F), 0.25f);
                case "uiFrameRed": return Lit("ArUi_FrameRed", Hex(0xD2302A), 0.25f);
                case "uiFrameBlue": return Lit("ArUi_FrameBlue", Hex(0x2D6BE0), 0.25f);
                case "uiCyan": return Unlit("ArUi_Cyan", Hex(0x3FD8F0));
                case "uiYellow": return Unlit("ArUi_Yellow", Hex(0xFFC928));
                case "uiGreen": return Unlit("ArUi_Green", Hex(0x39E26A));
                case "uiRed": return Unlit("ArUi_Red", Hex(0xFF4B3A));
                case "uiWhite": return Unlit("ArUi_White", Hex(0xF4F6FA));
                case "uiMagenta": return Unlit("ArUi_Magenta", Hex(0xE03CE8));
                case "buttonBezel": return Lit("ArUi_ButtonBezel", Hex(0x1A1F2B), 0.6f, 0.3f);
                case "buttonRim": return Unlit("ArUi_ButtonRim", Hex(0x8C9EC0));
                case "buttonCap": return Lit("ArUi_ButtonCap", Color.white, 0.55f, 0.05f);
                case "buttonShadow": return Unlit("ArUi_ButtonShadow", new Color(0f, 0f, 0f, 0.4f), true);
                case "ray": return Unlit("ArUi_Ray", new Color(1f, 1f, 1f, 0.6f), true);
                case "fade": return Overlay("ArFx_Fade");
                case "ghost": return Unlit("ArUi_Ghost", new Color(0.3f, 0.95f, 1f, 0.55f), true, true);
                case "flame": return Particle("ArFx_Flame", new Color(1f, 0.72f, 0.3f, 0.9f), true);
                case "smoke": return Particle("ArFx_Smoke", new Color(0.93f, 0.9f, 0.88f, 0.8f), false);
                case "dust": return Particle("ArFx_Dust", new Color(0.82f, 0.72f, 0.58f, 0.6f), false);
                case "spark": return Particle("ArFx_Spark", new Color(0.6f, 1f, 0.7f, 0.9f), true);
                default: throw new System.ArgumentException("unknown material key '" + key + "'");
            }
        }

        public static Material Skybox(bool day)
        {
            var m = LoadOrCreate(day ? "ArSky_Day" : "ArSky_Dusk", "Skybox/Procedural");
            m.SetFloat("_SunDisk", 1f);
            m.SetFloat("_SunSize", day ? 0.045f : 0.08f);
            m.SetFloat("_SunSizeConvergence", 5f);
            m.SetFloat("_AtmosphereThickness", day ? 0.85f : 1.35f);
            m.SetColor("_SkyTint", day ? new Color(0.35f, 0.58f, 0.95f) : new Color(0.78f, 0.52f, 0.7f));
            m.SetColor("_GroundColor", day ? new Color(0.55f, 0.62f, 0.7f) : new Color(0.55f, 0.4f, 0.42f));
            m.SetFloat("_Exposure", day ? 1.25f : 1.1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        public const string FontGlyphs = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~—–•·²°←→↑↓×÷−…‘’“”≈≤≥Δ";

        /// <summary>Static TMP font generated from the bundled Liberation Sans. Pre-filled, then set to Static so no runtime atlas edits happen.</summary>
        public static TMP_FontAsset Font()
        {
            if (font != null) return font;
            ArEditorPaths.EnsureFolder(ArEditorPaths.Fonts);
            string path = ArEditorPaths.Fonts + "/ArLiberationSans SDF.asset";
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null)
            {
                var src = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
                if (src == null) { font = TMP_Settings.defaultFontAsset; return font; }
                var fa = TMP_FontAsset.CreateFontAsset(src, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
                fa.name = "ArLiberationSans SDF";
                AssetDatabase.CreateAsset(fa, path);
                fa.atlasTextures[0].name = "ArLiberationSans Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                fa.material.name = "ArLiberationSans Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                font = fa;
            }
            if (!font.HasCharacters(FontGlyphs))
            {
                font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                string missing;
                font.TryAddCharacters(FontGlyphs, out missing);
                if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[Acceleration] font is missing glyphs: " + missing);
            }
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }
    }
}
