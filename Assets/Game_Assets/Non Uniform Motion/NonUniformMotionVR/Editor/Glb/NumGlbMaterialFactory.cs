using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>glTF PBR metallic-roughness -> URP/Lit: base colour (+texture), metallic, smoothness = 1 - roughness,
    /// emissive, alpha mode (OPAQUE / MASK + cutoff / BLEND) and double-sided culling.</summary>
    public static class NumGlbMaterialFactory
    {
        public static int TextureImage(NumGlbDocument doc, Dictionary<string, object> texInfo)
        {
            if (texInfo == null) return -1;
            int tex = NumGlbJson.Int(texInfo, "index", -1);
            if (tex < 0 || tex >= doc.Textures.Count) return -1;
            return NumGlbJson.Int(NumGlbJson.O(doc.Textures[tex]), "source", -1);
        }

        public static HashSet<int> LinearImages(NumGlbDocument doc)
        {
            var set = new HashSet<int>();
            foreach (var mo in doc.Materials)
            {
                var m = NumGlbJson.O(mo);
                var pbr = NumGlbJson.O(NumGlbJson.Get(m, "pbrMetallicRoughness"));
                int a = TextureImage(doc, NumGlbJson.O(NumGlbJson.Get(pbr, "metallicRoughnessTexture")));
                int b = TextureImage(doc, NumGlbJson.O(NumGlbJson.Get(m, "normalTexture")));
                int c = TextureImage(doc, NumGlbJson.O(NumGlbJson.Get(m, "occlusionTexture")));
                if (a >= 0) set.Add(a);
                if (b >= 0) set.Add(b);
                if (c >= 0) set.Add(c);
            }
            return set;
        }

        public static Material[] Build(NumGlbDocument doc, string prefix, string folder, Texture2D[] images)
        {
            NumEditorPaths.EnsureFolder(folder);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mats = doc.Materials;
            var result = new Material[Mathf.Max(1, mats.Count)];
            for (int i = 0; i < mats.Count; i++)
            {
                var m = NumGlbJson.O(mats[i]);
                string path = $"{folder}/{prefix}_mat{i}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
                mat.shader = shader;
                mat.name = $"{prefix}_mat{i}";
                var pbr = NumGlbJson.O(NumGlbJson.Get(m, "pbrMetallicRoughness"));
                var bc = NumGlbJson.Floats(pbr, "baseColorFactor") ?? new[] { 1f, 1f, 1f, 1f };
                var baseColor = new Color(bc[0], bc[1], bc[2], bc[3]);
                mat.SetColor("_BaseColor", baseColor);
                int baseImg = TextureImage(doc, NumGlbJson.O(NumGlbJson.Get(pbr, "baseColorTexture")));
                mat.SetTexture("_BaseMap", baseImg >= 0 && baseImg < images.Length ? images[baseImg] : null);
                mat.SetFloat("_Metallic", NumGlbJson.Float(pbr, "metallicFactor", 1f));
                mat.SetFloat("_Smoothness", 1f - NumGlbJson.Float(pbr, "roughnessFactor", 1f));
                var em = NumGlbJson.Floats(m, "emissiveFactor");
                int emImg = TextureImage(doc, NumGlbJson.O(NumGlbJson.Get(m, "emissiveTexture")));
                if ((em != null && (em[0] > 0f || em[1] > 0f || em[2] > 0f)) || emImg >= 0)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", em != null ? new Color(em[0], em[1], em[2]) : Color.white);
                    if (emImg >= 0 && emImg < images.Length) mat.SetTexture("_EmissionMap", images[emImg]);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
                else mat.DisableKeyword("_EMISSION");
                string alpha = NumGlbJson.Str(m, "alphaMode", "OPAQUE");
                bool blend = alpha == "BLEND", mask = alpha == "MASK";
                mat.SetFloat("_Surface", blend ? 1f : 0f);
                mat.SetFloat("_AlphaClip", mask ? 1f : 0f);
                mat.SetFloat("_Cutoff", NumGlbJson.Float(m, "alphaCutoff", 0.5f));
                if (mask) mat.EnableKeyword("_ALPHATEST_ON"); else mat.DisableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", blend ? "Transparent" : mask ? "TransparentCutout" : "Opaque");
                mat.SetFloat("_SrcBlend", blend ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
                mat.SetFloat("_DstBlend", blend ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
                mat.SetFloat("_ZWrite", blend ? 0f : 1f);
                if (blend) mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = blend ? (int)RenderQueue.Transparent : mask ? (int)RenderQueue.AlphaTest : -1;
                bool doubleSided = NumGlbJson.Get(m, "doubleSided") is bool d && d;
                mat.SetFloat("_Cull", doubleSided ? 0f : 2f);
                mat.doubleSidedGI = doubleSided;
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                result[i] = mat;
            }
            if (mats.Count == 0)
            {
                string path = $"{folder}/{prefix}_default.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
                result[0] = mat;
            }
            return result;
        }
    }
}