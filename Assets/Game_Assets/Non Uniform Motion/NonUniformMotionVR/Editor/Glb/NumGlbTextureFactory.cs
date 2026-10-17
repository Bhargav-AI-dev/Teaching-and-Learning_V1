using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Extracts embedded PNG/JPEG images (buffer-view images) to Generated/Textures and configures their
    /// importers (sRGB for colour, linear for data; point filtering for tiny palette swatches).</summary>
    public static class NumGlbTextureFactory
    {
        public static Texture2D[] Extract(NumGlbDocument doc, string prefix, string folder, HashSet<int> linearImages)
        {
            NumEditorPaths.EnsureFolder(folder);
            var images = doc.Images;
            var result = new Texture2D[images.Count];
            for (int i = 0; i < images.Count; i++)
            {
                var img = NumGlbJson.O(images[i]);
                int view = NumGlbJson.Int(img, "bufferView", -1);
                if (view < 0) { Debug.LogWarning($"[NUM GLB] {prefix} image {i} is not embedded; skipped"); continue; }
                string mime = NumGlbJson.Str(img, "mimeType", "image/png");
                string ext = mime == "image/jpeg" ? ".jpg" : ".png";
                string path = $"{folder}/{prefix}_img{i}{ext}";
                byte[] bytes = NumGlbBufferReader.Slice(doc, view);
                bool same = File.Exists(path) && FilesEqual(path, bytes);
                if (!same) File.WriteAllBytes(path, bytes);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                if (imp != null)
                {
                    var probe = new Texture2D(2, 2);
                    probe.LoadImage(bytes);
                    bool tiny = probe.width <= 64 && probe.height <= 64;
                    Object.DestroyImmediate(probe);
                    bool changed = false;
                    bool srgb = linearImages == null || !linearImages.Contains(i);
                    if (imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; changed = true; }
                    var filter = tiny ? FilterMode.Point : FilterMode.Bilinear;
                    if (imp.filterMode != filter) { imp.filterMode = filter; changed = true; }
                    if (imp.mipmapEnabled == tiny) { imp.mipmapEnabled = !tiny; changed = true; }
                    if (imp.textureCompression != TextureImporterCompression.Uncompressed && tiny) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                    if (changed) imp.SaveAndReimport();
                }
                result[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            return result;
        }

        static bool FilesEqual(string path, byte[] bytes)
        {
            var info = new FileInfo(path);
            if (info.Length != bytes.Length) return false;
            var existing = File.ReadAllBytes(path);
            for (int i = 0; i < bytes.Length; i++) if (existing[i] != bytes[i]) return false;
            return true;
        }
    }
}