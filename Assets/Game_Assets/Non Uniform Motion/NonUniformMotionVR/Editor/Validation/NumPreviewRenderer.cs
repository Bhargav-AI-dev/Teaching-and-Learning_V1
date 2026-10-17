using System.IO;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR.EditorTools
{
    /// <summary>Renders a camera to a PNG under Logs/NonUniformMotionVR/renders (two warm-up renders: the first batch
    /// render can be unlit).</summary>
    public static class NumPreviewRenderer
    {
        public const string Folder = NumEditorPaths.ReportFolder + "/renders";

        public static string Render(Camera cam, string name, int width = 1536, int height = 1024)
        {
            if (cam == null) return null;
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
            string path = Folder + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            return path;
        }
    }
}