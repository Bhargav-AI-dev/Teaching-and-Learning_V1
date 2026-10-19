using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>
    /// Writes embedded images to local texture assets. Base colour and emission import as sRGB, normal maps as NormalMap,
    /// and the glTF metallic-roughness map (G = roughness, B = metallic) becomes a URP mask
    /// (R = metallic, G = occlusion, A = smoothness) imported as linear.
    /// </summary>
    public sealed class EomGlbTextureBuilder
    {
        readonly EomGlbDocument doc;
        readonly string folder;
        readonly string prefix;
        readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        public int MaxSize = 2048;

        public EomGlbTextureBuilder(EomGlbDocument doc, string folder, string prefix)
        {
            this.doc = doc; this.folder = folder; this.prefix = prefix;
            EomEditorPaths.EnsureFolder(folder);
        }

        static string Ext(string mime) { return mime == "image/jpeg" ? ".jpg" : ".png"; }

        public static Texture2D Decode(byte[] bytes)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (!t.LoadImage(bytes, false)) throw new EomGlbFormatException("embedded image could not be decoded");
            return t;
        }

        public Texture2D DecodeImage(int imageIndex) { return Decode(doc.ImageBytes(imageIndex)); }

        public bool HasTranslucency(int imageIndex)
        {
            if (imageIndex < 0) return false;
            var t = DecodeImage(imageIndex);
            var px = t.GetPixels32();
            Object.DestroyImmediate(t);
            foreach (var c in px) if (c.a < 252) return true;
            return false;
        }

        static void Configure(string path, bool srgb, bool normal, int maxSize)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) throw new EomGlbFormatException("texture importer missing for " + path);
            bool dirty = false;
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != type) { imp.textureType = type; dirty = true; }
            if (imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; dirty = true; }
            if (imp.maxTextureSize != maxSize) { imp.maxTextureSize = maxSize; dirty = true; }
            if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; dirty = true; }
            if (dirty) imp.SaveAndReimport();
        }

        static bool SameBytes(string path, byte[] bytes)
        {
            if (!File.Exists(path) || new FileInfo(path).Length != bytes.Length) return false;
            var a = File.ReadAllBytes(path);
            for (int i = 0; i < a.Length; i++) if (a[i] != bytes[i]) return false;
            return true;
        }

        Texture2D WriteBytes(string name, byte[] bytes, bool srgb, bool normal)
        {
            string path = folder + "/" + name;
            Texture2D cached;
            if (cache.TryGetValue(path, out cached) && cached != null) return cached;
            if (!SameBytes(path, bytes)) { File.WriteAllBytes(path, bytes); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); }
            Configure(path, srgb, normal, MaxSize);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            cache[path] = tex;
            return tex;
        }

        public Texture2D Color(int imageIndex)
        {
            if (imageIndex < 0) return null;
            return WriteBytes(prefix + "_Image" + imageIndex + Ext(doc.Images[imageIndex].MimeType), doc.ImageBytes(imageIndex), true, false);
        }

        public Texture2D Normal(int imageIndex)
        {
            if (imageIndex < 0) return null;
            return WriteBytes(prefix + "_Image" + imageIndex + "_Normal" + Ext(doc.Images[imageIndex].MimeType), doc.ImageBytes(imageIndex), false, true);
        }

        public Texture2D SaveGenerated(string name, Texture2D tex, bool srgb)
        {
            return WriteBytes(name + ".png", tex.EncodeToPNG(), srgb, false);
        }

        /// <summary>glTF MR (+ optional occlusion R) to a URP mask: R metallic, G occlusion, B 0, A smoothness. Factors are baked in.</summary>
        public static Color32[] ConvertMetallicRoughness(Color32[] mr, Color32[] occlusion, float metallicFactor, float roughnessFactor)
        {
            var o = new Color32[mr.Length];
            for (int i = 0; i < mr.Length; i++)
            {
                float rough = Mathf.Clamp01(mr[i].g / 255f * roughnessFactor);
                float metal = Mathf.Clamp01(mr[i].b / 255f * metallicFactor);
                byte occ = occlusion != null ? occlusion[i].r : (byte)255;
                o[i] = new Color32((byte)Mathf.RoundToInt(metal * 255f), occ, 0, (byte)Mathf.RoundToInt((1f - rough) * 255f));
            }
            return o;
        }

        public Texture2D MaskMap(EomGlbDocument.Material m)
        {
            int mrImg = doc.ImageOf(m.MetallicRoughnessTexture);
            if (mrImg < 0) return null;
            int occImg = doc.ImageOf(m.OcclusionTexture);
            var mr = DecodeImage(mrImg);
            Color32[] occ = null;
            if (occImg >= 0)
            {
                var o = occImg == mrImg ? mr : DecodeImage(occImg);
                if (o.width == mr.width && o.height == mr.height) occ = o.GetPixels32();
                if (o != mr) Object.DestroyImmediate(o);
            }
            var outTex = new Texture2D(mr.width, mr.height, TextureFormat.RGBA32, false, true);
            outTex.SetPixels32(ConvertMetallicRoughness(mr.GetPixels32(), occ, m.Metallic, m.Roughness));
            outTex.Apply(false);
            var saved = WriteBytes(prefix + "_Image" + mrImg + "_Mask.png", outTex.EncodeToPNG(), false, false);
            Object.DestroyImmediate(mr); Object.DestroyImmediate(outTex);
            return saved;
        }
    }
}