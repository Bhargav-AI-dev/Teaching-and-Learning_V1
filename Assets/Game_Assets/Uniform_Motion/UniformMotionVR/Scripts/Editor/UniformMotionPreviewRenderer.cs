using System.IO;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR.EditorTools
{
    /// <summary>Renders a camera to a PNG (two warm-up renders: the first batch render can be unlit).</summary>
    public static class UniformMotionPreviewRenderer
    {
        public const string Folder = "Logs/UniformMotionVR/renders";

        public static void Render(Camera cam, string name, int width = 1600, int height = 900)
        {
            if (cam == null) return;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var previous = cam.targetTexture;
            var active = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            cam.targetTexture = previous;
            RenderTexture.active = active;
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Folder + "/" + name + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}