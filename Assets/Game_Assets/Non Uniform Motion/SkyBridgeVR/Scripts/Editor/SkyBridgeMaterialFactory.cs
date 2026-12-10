using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>
    /// Creates (or updates in place) the lesson's own URP materials and generated textures under Generated/. Shared,
    /// few and simple: lit opaque for scenery, emissive for glow, unlit transparent for the head-locked fade and
    /// vignette. Source art materials are never edited.
    /// </summary>
    public static class SkyBridgeMaterialFactory
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static void Clear() { cache.Clear(); softDot = null; }

        public static Material Lit(string name, Color color, float smoothness = 0.15f, Color? emission = null, float metallic = 0f)
        {
            var m = Load(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Unlit, transparent, always on top: for head-locked fade and vignette quads.</summary>
        public static Material Overlay(string name, Texture2D texture, int queue)
        {
            var m = Load(name, "Universal Render Pipeline/Unlit");
            m.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0f));
            if (texture != null) m.SetTexture("_BaseMap", texture);
            MakeTransparent(m);
            if (m.HasProperty("_ZTest")) m.SetFloat("_ZTest", (float)CompareFunction.Always);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.renderQueue = queue;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>URP particle material (unlit, alpha blended) with a soft round dot.</summary>
        public static Material Particle(string name, Color color)
        {
            var m = Load(name, "Universal Render Pipeline/Particles/Unlit");
            m.SetTexture("_BaseMap", SoftDot());
            m.SetColor("_BaseColor", color);
            MakeTransparent(m);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D softDot;

        static Texture2D SoftDot()
        {
            if (softDot != null) return softDot;
            softDot = Texture("SB_SoftDot", 64, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) / 0.5f;
                return new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d));
            }, false);
            return softDot;
        }

        public static Material Transparent(string name, Color color, Color? emission = null)
        {
            var m = Lit(name, color, 0.6f, emission);
            MakeTransparent(m);
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
        }

        public static Material Skybox()
        {
            string path = SkyBridgeEditorPaths.Materials + "/SB_Sky.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetFloat("_SunSize", 0.035f);
            m.SetFloat("_AtmosphereThickness", 0.72f);
            m.SetColor("_SkyTint", new Color(0.42f, 0.62f, 0.95f));
            m.SetColor("_GroundColor", new Color(0.62f, 0.78f, 0.95f));
            m.SetFloat("_Exposure", 1.25f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Load(string name, string shader)
        {
            if (cache.TryGetValue(name, out var cached) && cached != null) return cached;
            SkyBridgeEditorPaths.Ensure(SkyBridgeEditorPaths.Materials);
            string path = SkyBridgeEditorPaths.Materials + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find(shader);
            if (m == null)
            {
                m = new Material(sh) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != sh) m.shader = sh;
            cache[name] = m;
            return m;
        }

        // ------------------------------------------------------------------ generated textures

        /// <summary>Radial vignette: clear centre, opaque rim.</summary>
        public static Texture2D VignetteTexture()
        {
            return Texture("SB_Vignette", 128, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) / 0.5f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, d));
                return new Color(1f, 1f, 1f, a);
            }, false);
        }

        /// <summary>A white heart for the life slots.</summary>
        public static Sprite HeartSprite()
        {
            var tex = Texture("SB_Heart", 128, (u, v) =>
            {
                float x = (u - 0.5f) * 2.6f, y = (v - 0.45f) * 2.6f;
                float f = Mathf.Pow(x * x + y * y - 1f, 3f) - x * x * y * y * y;
                float a = Mathf.Clamp01(-f * 40f);
                return new Color(1f, 1f, 1f, a);
            }, true);
            return SpriteAt(tex, Vector4.zero);
        }

        /// <summary>A rounded rectangle for 9-sliced panels and buttons.</summary>
        public static Sprite RoundedSprite()
        {
            const int n = 64; const float r = 16f;
            var tex = Texture("SB_Rounded", n, (u, v) =>
            {
                float x = u * n, y = v * n;
                float cx = Mathf.Clamp(x, r, n - r), cy = Mathf.Clamp(y, r, n - r);
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                return new Color(1f, 1f, 1f, Mathf.Clamp01(r - d + 0.5f));
            }, true);
            return SpriteAt(tex, new Vector4(20, 20, 20, 20));
        }

        static Texture2D Texture(string name, int size, System.Func<float, float, Color> pixel, bool sprite)
        {
            SkyBridgeEditorPaths.Ensure(SkyBridgeEditorPaths.Textures);
            string path = SkyBridgeEditorPaths.Textures + "/" + name + ".png";
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, pixel((x + 0.5f) / size, (y + 0.5f) / size));
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = !sprite;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 256;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Sprite SpriteAt(Texture2D tex, Vector4 border)
        {
            string path = AssetDatabase.GetAssetPath(tex);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.spritePixelsPerUnit = 100;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
