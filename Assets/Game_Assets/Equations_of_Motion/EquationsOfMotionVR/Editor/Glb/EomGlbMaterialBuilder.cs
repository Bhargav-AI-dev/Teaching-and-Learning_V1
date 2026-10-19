using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>
    /// Builds URP/Lit materials from glTF materials. Factors are linear in glTF and converted to gamma for SetColor.
    /// KHR_materials_emissive_strength multiplies the HDR emission colour. KHR_materials_specular has no exact URP Lit
    /// equivalent; factor 1 with a white colour equals the default dielectric response, so it is recorded but not applied.
    /// </summary>
    public static class EomGlbMaterialBuilder
    {
        public static Material LoadOrCreate(string path, Shader shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader != shader) m.shader = shader;
            return m;
        }

        public static void SetSurface(Material m, bool transparent, bool doubleSided)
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
            m.SetFloat("_Cull", doubleSided ? 0f : 2f);
        }

        public static Material Build(EomGlbDocument doc, int materialIndex, EomGlbTextureBuilder tex, string path, Texture2D baseOverride = null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new EomGlbFormatException("URP Lit shader not found");
            var g = materialIndex >= 0 ? doc.Materials[materialIndex] : new EomGlbDocument.Material();
            var m = LoadOrCreate(path, shader);
            m.name = System.IO.Path.GetFileNameWithoutExtension(path);

            var baseTex = baseOverride != null ? baseOverride : tex.Color(doc.ImageOf(g.BaseColorTexture));
            var bc = g.BaseColor.gamma; bc.a = g.BaseColor.a;
            m.SetColor("_BaseColor", bc);
            m.SetTexture("_BaseMap", baseTex);

            bool transparent = false;
            if (g.AlphaMode == "BLEND") transparent = g.BaseColor.a < 0.99f || tex.HasTranslucency(doc.ImageOf(g.BaseColorTexture));
            SetSurface(m, transparent, g.DoubleSided);
            if (g.AlphaMode == "MASK") { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", g.AlphaCutoff); m.EnableKeyword("_ALPHATEST_ON"); }
            else { m.SetFloat("_AlphaClip", 0f); m.DisableKeyword("_ALPHATEST_ON"); }

            var normal = tex.Normal(doc.ImageOf(g.NormalTexture));
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", g.NormalTexture.Valid ? g.NormalTexture.Scale : 1f);
            if (normal != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");

            var mask = tex.MaskMap(g);
            m.SetTexture("_MetallicGlossMap", mask);
            bool occ = mask != null && g.OcclusionTexture.Valid;
            m.SetTexture("_OcclusionMap", occ ? mask : null);
            if (mask != null) { m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f); m.SetFloat("_Metallic", 1f); }
            else { m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f - g.Roughness); m.SetFloat("_Metallic", g.Metallic); }
            if (occ) { m.EnableKeyword("_OCCLUSIONMAP"); m.SetFloat("_OcclusionStrength", g.OcclusionTexture.Scale); }
            else m.DisableKeyword("_OCCLUSIONMAP");
            m.SetFloat("_SmoothnessTextureChannel", 0f);

            var emissionTex = tex.Color(doc.ImageOf(g.EmissiveTexture));
            if (g.Emissive.maxColorComponent > 0.0001f)
            {
                var e = g.Emissive.gamma * g.EmissiveStrength;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(e.r, e.g, e.b, 1f));
                m.SetTexture("_EmissionMap", emissionTex);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.SetTexture("_EmissionMap", null); }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}