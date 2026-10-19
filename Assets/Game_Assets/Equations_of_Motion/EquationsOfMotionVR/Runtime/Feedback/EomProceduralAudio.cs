using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Code-generated sound effects (no audio files). Volume follows comfort settings.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class EomProceduralAudio : MonoBehaviour
    {
        public EomComfortSettings comfort;
        readonly Dictionary<EomSound, AudioClip> clips = new Dictionary<EomSound, AudioClip>();
        AudioSource source;
        public EomSound? LastPlayed { get; private set; }

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0f;
            Build();
        }

        void OnEnable() { EomPressButton.AnyPressed += OnAnyPressed; }
        void OnDisable() { EomPressButton.AnyPressed -= OnAnyPressed; }
        void OnAnyPressed(EomPressButton b, int slot) { Play(EomSound.Click); }

        static AudioClip Tone(string name, float seconds, System.Func<float, float> wave)
        {
            const int rate = 22050;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)rate; float env = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((seconds - t) / 0.05f); data[i] = wave(t) * env * 0.5f; }
            var c = AudioClip.Create(name, n, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }

        void Build()
        {
            if (clips.Count > 0) return;
            clips[EomSound.Click] = Tone("click", 0.05f, t => Mathf.Sin(2 * Mathf.PI * 900f * t));
            clips[EomSound.Snap] = Tone("snap", 0.09f, t => Mathf.Sin(2 * Mathf.PI * (600f + 900f * t) * t));
            clips[EomSound.Success] = Tone("success", 0.45f, t => Mathf.Sin(2 * Mathf.PI * (t < 0.15f ? 523f : (t < 0.3f ? 659f : 784f)) * t));
            clips[EomSound.Error] = Tone("error", 0.3f, t => Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 140f * t)) * 0.5f);
            clips[EomSound.Laser] = Tone("laser", 0.18f, t => Mathf.Sin(2 * Mathf.PI * (1400f - 4000f * t) * t));
            clips[EomSound.Hatch] = Tone("hatch", 1.2f, t => Mathf.Sin(2 * Mathf.PI * 70f * t) * 0.7f + Mathf.Sin(2 * Mathf.PI * 113f * t) * 0.3f);
            clips[EomSound.Fanfare] = Tone("fanfare", 0.9f, t => Mathf.Sin(2 * Mathf.PI * (t < 0.2f ? 392f : (t < 0.4f ? 523f : (t < 0.6f ? 659f : 784f))) * t));
        }

        public void Play(EomSound s)
        {
            LastPlayed = s;
            if (source == null) { source = GetComponent<AudioSource>(); Build(); }
            float vol = comfort != null ? comfort.volume : 0.8f;
            if (vol <= 0f) return;
            AudioClip c;
            if (clips.TryGetValue(s, out c)) source.PlayOneShot(c, vol);
        }
    }
}