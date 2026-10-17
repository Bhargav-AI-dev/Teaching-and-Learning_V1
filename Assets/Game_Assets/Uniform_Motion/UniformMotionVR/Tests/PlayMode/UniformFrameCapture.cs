using System.IO;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR.Tests
{
    /// <summary>Renders the head camera into Logs/UniformMotionVR/renders for visual review against the reference.</summary>
    public static class UniformFrameCapture
    {
        public static void Save(Camera cam, string name, int width = 1600, int height = 900)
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
            Directory.CreateDirectory("Logs/UniformMotionVR/renders");
            File.WriteAllBytes("Logs/UniformMotionVR/renders/play_" + name + ".png", tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }
    }
}