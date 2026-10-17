using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;

namespace TeachingAndLearning.VelocityVR.EditorTools
{
    /// <summary>Creates (idempotently) the generated solid-colour URP materials, the dynamic font and asset folders.</summary>
    public static class VelocityAssetFactory
    {
        public const string Root = "Assets/Game_Assets/Velocity/TrainVelocityVR";
        public const string Generated = Root + "/Generated";
        public const string MaterialsFolder = Generated + "/Materials";
        public const string MeshesFolder = Generated + "/Meshes";
        public const string FontPath = Generated + "/Fonts/Velocity_LiberationSans.asset";
        const string SourceFont = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";

        static TMP_FontAsset cachedFont;

        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static void EnsureAllFolders()
        {
            foreach (var f in new[] { "Generated/Meshes", "Generated/Materials", "Generated/Textures", "Generated/Prefabs", "Generated/RenderTextures", "Generated/Fonts", "Generated/ImportReports",
                "Data/Tuning", "Data/LevelDefinitions", "Data/Variants", "Data/Quiz", "Data/Import", "Prefabs/Runtime", "Prefabs/UI", "Prefabs/Interactions", "Input" })
                EnsureFolder(Root + "/" + f);
        }

        public static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Material LoadOrCreateMaterial(string name, string shaderName)
        {
            string path = MaterialsFolder + "/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader) mat.shader = shader;
            return mat;
        }

        /// <summary>Opaque URP Lit solid colour (no textures).</summary>
        public static Material Lit(string name, Color color, float smoothness = 0.12f, float metallic = 0f, bool emissive = false, Color emission = default)
        {
            var m = LoadOrCreateMaterial(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Surface", 0f);
            m.SetOverrideTag("RenderType", "Opaque");
            m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = -1;
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else m.DisableKeyword("_EMISSION");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>URP Unlit solid colour, opaque or alpha-blended.</summary>
        public static Material Unlit(string name, Color color, bool transparent = false)
        {
            var m = LoadOrCreateMaterial(name, "Universal Render Pipeline/Unlit");
            m.SetColor("_BaseColor", color);
            SetTransparency(m, transparent);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Alpha-blended URP Lit (zones, ghosts, water).</summary>
        public static Material TransparentLit(string name, Color color, float smoothness = 0.3f, bool emissive = false)
        {
            var m = LoadOrCreateMaterial(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            SetTransparency(m, true);
            if (emissive) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(color.r, color.g, color.b) * 0.4f); }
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
            m.SetFloat("_SrcBlendAlpha", transparent ? (float)BlendMode.One : (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", transparent ? 0f : 1f);
            if (transparent) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = transparent ? (int)RenderQueue.Transparent : -1;
        }

        public static Material Textured(string name, Texture2D texture, Color tint)
        {
            var m = Lit(name, tint, 0.1f);
            m.SetTexture("_BaseMap", texture);
            m.SetTexture("_MainTex", texture);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Monitor(string name, RenderTexture rt)
        {
            var m = Unlit(name, Color.white);
            m.SetTexture("_BaseMap", rt);
            m.SetTexture("_MainTex", rt);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Sky()
        {
            var m = LoadOrCreateMaterial("Velocity_Sky", "Skybox/Procedural");
            m.SetFloat("_SunDisk", 2f);
            m.SetFloat("_SunSize", 0.035f);
            m.SetFloat("_SunSizeConvergence", 6f);
            m.SetFloat("_AtmosphereThickness", 0.75f);
            m.SetColor("_SkyTint", new Color(0.42f, 0.62f, 0.95f));
            m.SetColor("_GroundColor", new Color(0.55f, 0.66f, 0.5f));
            m.SetFloat("_Exposure", 1.25f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Dynamic SDF font generated from the TextMesh Pro essentials LiberationSans file, pre-filled with
        /// every glyph the game prints.</summary>
        public static TMP_FontAsset Font()
        {
            if (cachedFont != null) return cachedFont;
            cachedFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (cachedFont == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>(SourceFont);
                if (source == null) { cachedFont = TMP_Settings.defaultFontAsset; return cachedFont; }
                EnsureFolder(Path.GetDirectoryName(FontPath).Replace('\\', '/'));
                var fa = TMP_FontAsset.CreateFontAsset(source, 64, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
                fa.name = "Velocity_LiberationSans";
                AssetDatabase.CreateAsset(fa, FontPath);
                fa.atlasTextures[0].name = "Velocity_LiberationSans Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                fa.material.name = "Velocity_LiberationSans Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                cachedFont = fa;
            }
            string glyphs = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~\u2014\u2013\u2022\u00B7\u00B2\u2190\u2192\u2191\u2193\u00D7\u2212\u2026\u2019\u201C\u201D";
            if (cachedFont.atlasPopulationMode != AtlasPopulationMode.Dynamic) cachedFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            cachedFont.TryAddCharacters(glyphs, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[Velocity Build] Font is missing glyphs: " + missing);
            // Static atlas: every glyph is baked at build time, so the font never changes while playing. A dynamic
            // font fires TextMesh Pro's font-changed event at runtime, which throws MissingReferenceException in the
            // editor for text objects left over from a scene that was reloaded.
            cachedFont.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(cachedFont);
            return cachedFont;
        }

        public static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = MeshesFolder + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                mesh.name = name;
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            existing.Clear();
            existing.indexFormat = mesh.indexFormat;
            existing.SetVertices(mesh.vertices);
            existing.SetNormals(mesh.normals);
            existing.SetUVs(0, mesh.uv);
            existing.subMeshCount = mesh.subMeshCount;
            for (int i = 0; i < mesh.subMeshCount; i++) existing.SetTriangles(mesh.GetTriangles(i), i, true);
            existing.RecalculateBounds();
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        public static Color Hex(int rgb) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f); }
    }
}