// SpeedMaterials: creates or updates the game's URP materials under Assets/Game_Assets/Speed/Materials (Lit, Unlit, alpha-clipped
// decals, inverted-hull outline, transparent fader, particles). Emission is enabled on everything that flashes.
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpeedParcelSort.Editor
{
    public static class SpeedMaterials
    {
        public const string Dir = "Assets/Game_Assets/Speed/Materials/";

        static Material GetOrCreate(string name, string shaderName)
        {
            System.IO.Directory.CreateDirectory(Dir);
            string path = Dir + name + ".mat";
            var sh = Shader.Find(shaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader != sh) m.shader = sh;
            m.enableInstancing = true;
            return m;
        }

        public static Material Lit(string name, Color c, float smooth = 0.45f, Texture tex = null, Vector2? tiling = null, Color? emission = null, float metallic = 0f)
        {
            var m = GetOrCreate(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metallic);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission ?? Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetFloat("_AlphaClip", 0f);
            m.DisableKeyword("_ALPHATEST_ON");
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Decal(string name, Texture tex, Color tint)
        {
            var m = Lit(name, tint, 0.35f, tex);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Unlit(string name, Color c, Texture tex = null)
        {
            var m = GetOrCreate(name, "Universal Render Pipeline/Unlit");
            m.SetColor("_BaseColor", c);
            m.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Outline(string name, Color c)
        {
            var m = Unlit(name, c);
            m.SetFloat("_Cull", (float)CullMode.Front);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Transparent(string name, Color c, bool overlay)
        {
            var m = GetOrCreate(name, "Universal Render Pipeline/Unlit");
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (overlay) { m.SetFloat("_ZTest", (float)CompareFunction.Always); m.renderQueue = 4000; }
            else m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Particles(string name)
        {
            var m = GetOrCreate(name, "Universal Render Pipeline/Particles/Unlit");
            m.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}