// SpeedAudioGen: synthesises the game's sounds into 16-bit mono WAV files (click, C-E-G chime, square-wave buzz,
// whoosh, countdown beeps, GO, fanfare, seamless belt hum loop, missed, deny, guide blip).
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SpeedParcelSort.Editor
{
    public static class SpeedAudioGen
    {
        public const string Dir = "Assets/Game_Assets/Speed/Audio/Generated/";
        const int Rate = 44100;

        public static void GenerateAll()
        {
            Directory.CreateDirectory(Dir);
            Write("click", 0.05f, t => Sine(2200, t) * Env(t, 0.002f, 0.04f) * 0.6f);
            Write("chime", 0.75f, t => (Note(523.25f, t, 0f) + Note(659.25f, t, 0.08f) + Note(783.99f, t, 0.16f)) * 0.35f);
            Write("buzz", 0.25f, t => Square(110, t) * Env(t, 0.005f, 0.24f) * 0.35f);
            var rnd = new System.Random(5);
            float lp = 0f;
            Write("whoosh", 0.35f, t =>
            {
                float n = (float)(rnd.NextDouble() * 2 - 1);
                float k = Mathf.Lerp(0.05f, 0.35f, Mathf.Sin(Mathf.PI * t / 0.35f));
                lp += (n - lp) * k;
                return lp * Mathf.Sin(Mathf.PI * t / 0.35f) * 0.8f;
            });
            Write("countdown", 0.14f, t => Sine(880, t) * Env(t, 0.004f, 0.13f) * 0.5f);
            Write("go", 0.35f, t => (Sine(1320, t) + 0.5f * Sine(1760, t)) * Env(t, 0.004f, 0.34f) * 0.4f);
            Write("fanfare", 1.3f, t => (Note(523.25f, t, 0f) + Note(659.25f, t, 0.15f) + Note(783.99f, t, 0.3f) + Note(1046.5f, t, 0.45f) * 1.2f) * 0.28f);
            float humLen = 2f;
            var rh = new System.Random(9);
            float hl = 0f;
            Write("belt_hum", humLen, t =>
            {
                float n = (float)(rh.NextDouble() * 2 - 1);
                hl += (n - hl) * 0.02f;
                return (0.5f * Sine(60, t) + 0.25f * Sine(120, t) + 0.12f * Sine(180, t) + hl * 0.8f) * 0.35f;
            });
            Write("missed", 0.32f, t => Sine(400 - 600 * t, t) * Env(t, 0.005f, 0.3f) * 0.5f);
            Write("deny", 0.18f, t => Square(200, t) * (t < 0.07f || t > 0.1f ? 1f : 0f) * Env(t, 0.003f, 0.17f) * 0.25f);
            Write("blip", 0.09f, t => Sine(620 + 400 * t, t) * Env(t, 0.004f, 0.08f) * 0.4f);
            AssetDatabase.Refresh();
            foreach (var n in new[] { "belt_hum" })
            {
                var imp = (AudioImporter)AssetImporter.GetAtPath(Dir + n + ".wav");
                if (imp == null) continue;
                var s = imp.defaultSampleSettings;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
            }
        }

        static float Sine(float f, float t) { return Mathf.Sin(2f * Mathf.PI * f * t); }
        static float Square(float f, float t) { return Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t)); }
        static float Env(float t, float attack, float release) { return Mathf.Clamp01(t / attack) * Mathf.Clamp01(1f - (t - attack) / Mathf.Max(1e-4f, release)); }
        static float Note(float f, float t, float start)
        {
            float u = t - start;
            if (u < 0f) return 0f;
            return (Sine(f, u) + 0.3f * Sine(2 * f, u)) * Mathf.Exp(-u * 5f) * Mathf.Clamp01(u / 0.005f);
        }

        static void Write(string name, float seconds, Func<float, float> f)
        {
            int n = Mathf.RoundToInt(seconds * Rate);
            using (var fs = new FileStream(Dir + name + ".wav", FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + n * 2); w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(n * 2);
                for (int i = 0; i < n; i++)
                {
                    float v = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
                    w.Write((short)(v * 32000));
                }
            }
        }

        public static AudioClip Load(string name) { return AssetDatabase.LoadAssetAtPath<AudioClip>(Dir + name + ".wav"); }
    }
}