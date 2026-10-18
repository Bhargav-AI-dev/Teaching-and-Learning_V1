using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.EditorTools
{
    /// <summary>Builds textureless URP/Lit materials from glTF PBR factors. The source glass stays opaque (derived transparent glass lives elsewhere).</summary>
    public static class ArGlbMaterialBuilder
    {
        public const string SourcePrefix = "ArSrc_";

        /// <summary>Linear glTF colour to the gamma-authored colour Unity expects in a Color property.</summary>
        public static Color ToUnityColor(float[] linearRgba)
        {
            return new Color(linearRgba[0], linearRgba[1], linearRgba[2], linearRgba[3]).gamma;
        }

        public static void Apply(Material m, ArGlbDocument.Material src)
        {
            var c = ToUnityColor(src.BaseColor);
            c.a = 1f;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Metallic", Mathf.Clamp01(src.Metallic));
            m.SetFloat("_Smoothness", 1f - Mathf.Clamp01(src.Roughness));
            m.SetFloat("_Surface", 0f);
            m.enableInstancing = true;
        }

        /// <summary>Creates or refreshes one material asset per glTF material and returns them in glTF order.</summary>
        public static Material[] BuildAll(ArGlbDocument doc, string folder)
        {
            ArEditorPaths.EnsureFolder(folder);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new ArGlbException("URP Lit shader not found");
            var result = new Material[doc.Materials.Count];
            for (int i = 0; i < doc.Materials.Count; i++)
            {
                string path = folder + "/" + SourcePrefix + doc.Materials[i].Name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(shader) { name = SourcePrefix + doc.Materials[i].Name }; AssetDatabase.CreateAsset(m, path); }
                else m.shader = shader;
                Apply(m, doc.Materials[i]);
                EditorUtility.SetDirty(m);
                result[i] = m;
            }
            return result;
        }
    }
}
