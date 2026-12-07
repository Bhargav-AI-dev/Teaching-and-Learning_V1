using System;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Procedurally synthesised lesson sounds (no downloaded audio). All generators are deterministic. The glass sound is a short
    /// crack transient plus decaying inharmonic high partials and scattered tinkles - a light, non-violent "glass" cue.
    /// </summary>
    public static class NSAudioSynth
    {
        public const int SampleRate = 44100;

        public static float[] GlassShatterSamples(int seed = 7)
        {
            var rng = new System.Random(seed);
            int n = (int)(SampleRate * 0.9f);
            var data = new float[n];
            // crack: filtered noise burst
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * 0.55f;
                float hp = noise - lp;
                data[i] += hp * Mathf.Exp(-t * 38f) * 0.9f;
            }
            // ringing partials
            float[] freqs = { 2210f, 3170f, 4380f, 5230f, 6710f, 7940f };
            for (int k = 0; k < freqs.Length; k++)
            {
                float f = freqs[k] * (0.97f + 0.06f * (float)rng.NextDouble());
                float decay = 7f + 5f * k;
                float amp = 0.22f / (1f + 0.35f * k);
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / SampleRate;
                    data[i] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * decay) * amp;
                }
            }
            // impact body: low thump so the punch feels solid
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float f = 95f - 40f * Mathf.Min(1f, t * 8f);
                data[i] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 18f) * 0.55f;
            }
            // broadband crash tail (the glass collapsing)
            float lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp2 += (noise - lp2) * 0.35f;
                data[i] += lp2 * Mathf.Exp(-t * 6f) * 0.35f * Mathf.Min(1f, t * 40f);
            }
            // tinkles: falling fragments
            for (int p = 0; p < 26; p++)
            {
                int start = (int)(SampleRate * (0.05 + rng.NextDouble() * 0.6));
                float f = 3000f + (float)rng.NextDouble() * 6000f;
                float amp = 0.08f + 0.1f * (float)rng.NextDouble();
                int len = SampleRate / 12;
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float t = (float)i / SampleRate;
                    data[start + i] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 60f) * amp;
                }
            }
            Normalize(data, 0.97f);
            FadeEdges(data, 32, 2000);
            return data;
        }

        public static float[] ToneSamples(float[] freqs, float noteSeconds, float gap, float decay, float volume)
        {
            int noteLen = (int)(SampleRate * noteSeconds);
            int step = (int)(SampleRate * (noteSeconds + gap));
            int n = step * (freqs.Length - 1) + noteLen;
            var data = new float[n];
            for (int k = 0; k < freqs.Length; k++)
            {
                int start = step * k;
                for (int i = 0; i < noteLen && start + i < n; i++)
                {
                    float t = (float)i / SampleRate;
                    float env = Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * decay);
                    float s = Mathf.Sin(2f * Mathf.PI * freqs[k] * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * freqs[k] * t);
                    data[start + i] += s * env * volume;
                }
            }
            Normalize(data, volume);
            FadeEdges(data, 16, 600);
            return data;
        }

        public static AudioClip Create(string name, float[] data)
        {
            var clip = AudioClip.Create(name, Math.Max(1, data.Length), 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip GlassShatter() { return Create("NS_GlassShatter", GlassShatterSamples()); }
        /// <summary>Short glassy tick for a punch that was too soft to break the window.</summary>
        public static float[] CrackSamples(int seed = 3)
        {
            var rng = new System.Random(seed);
            int n = (int)(SampleRate * 0.18f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = noise * Mathf.Exp(-t * 90f) * 0.6f
                          + Mathf.Sin(2f * Mathf.PI * 3900f * t) * Mathf.Exp(-t * 40f) * 0.35f
                          + Mathf.Sin(2f * Mathf.PI * 5650f * t) * Mathf.Exp(-t * 55f) * 0.25f;
            }
            Normalize(data, 0.6f);
            FadeEdges(data, 16, 400);
            return data;
        }

        public static AudioClip Crack() { return Create("NS_Crack", CrackSamples()); }

        public static AudioClip Correct() { return Create("NS_Correct", ToneSamples(new[] { 659.25f, 880f }, 0.16f, 0.02f, 9f, 0.6f)); }
        public static AudioClip Wrong() { return Create("NS_Wrong", ToneSamples(new[] { 330f, 262f }, 0.14f, 0.03f, 10f, 0.45f)); }
        public static AudioClip Click() { return Create("NS_Click", ToneSamples(new[] { 1320f }, 0.04f, 0f, 60f, 0.35f)); }
        /// <summary>Soft two-note chime for the instruction pop-up.</summary>
        public static AudioClip Chime() { return Create("NS_Chime", ToneSamples(new[] { 783.99f, 1174.66f }, 0.2f, 0.015f, 7f, 0.32f)); }
        public static AudioClip Success() { return Create("NS_Success", ToneSamples(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.18f, 0.03f, 6f, 0.65f)); }

        static void Normalize(float[] data, float peak)
        {
            float max = 1e-6f;
            for (int i = 0; i < data.Length; i++) max = Mathf.Max(max, Mathf.Abs(data[i]));
            float k = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= k;
        }

        static void FadeEdges(float[] data, int fadeIn, int fadeOut)
        {
            for (int i = 0; i < fadeIn && i < data.Length; i++) data[i] *= (float)i / fadeIn;
            for (int i = 0; i < fadeOut && i < data.Length; i++) data[data.Length - 1 - i] *= (float)i / fadeOut;
        }
    }
}
