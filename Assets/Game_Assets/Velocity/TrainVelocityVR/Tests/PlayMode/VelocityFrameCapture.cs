using System.IO;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR.Tests
{
    /// <summary>Renders a camera into a PNG under Logs/VelocityVR/renders for visual review.</summary>
    public static class VelocityFrameCapture
    {
        public static void Save(Camera cam, string name, int width = 1280, int height = 720)
        {
            if (cam == null) return;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var previousTarget = cam.targetTexture;
            var previousActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            cam.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            Directory.CreateDirectory("Logs/VelocityVR/renders");
            File.WriteAllBytes("Logs/VelocityVR/renders/" + name + ".png", tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }
    }
}