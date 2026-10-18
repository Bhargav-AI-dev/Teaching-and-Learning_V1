using System;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Code-generated audio (no imported clips): engine rumble loop, click, success chime, warning buzz, retro hiss. Every cue has a
    /// visual caption equivalent. Volume and mute come from the accessibility settings.
    /// </summary>
    public sealed class ArProceduralAudioService : MonoBehaviour
    {
        public const int SampleRate = 22050;

        public ArAccessibilitySettings settings;
        public ArMissionHudPresenter captions;
        public ArRocketSimulationController simulation;
        public ArControlInputRouter router;
        public ArRocketEffectsView effects;

        AudioSource rumble, hiss, oneShot;
        AudioClip clipRumble, clipHiss, clipClick, clipChime, clipBuzz, clipTick, clipExplosion, clipAlarm;
        float rumbleLevel;

        public AudioClip Rumble { get { return clipRumble; } }
        public AudioClip Click { get { return clipClick; } }
        public AudioClip Chime { get { return clipChime; } }
        public AudioClip Buzz { get { return clipBuzz; } }
        public AudioClip Explosion { get { return clipExplosion; } }
        public int CuesPlayed { get; private set; }
        public int ExplosionsPlayed { get; private set; }

        void Awake()
        {
            clipRumble = MakeRumble();
            clipHiss = MakeHiss();
            clipClick = MakeTone("ArClick", 0.05f, 1500f, 0.5f, 60f);
            clipTick = MakeTone("ArTick", 0.03f, 900f, 0.4f, 90f);
            clipChime = MakeChime();
            clipBuzz = MakeTone("ArBuzz", 0.35f, 110f, 0.45f, 3f, true);
            clipExplosion = MakeExplosion();
            clipAlarm = MakeTone("ArAlarm", 0.25f, 520f, 0.3f, 6f);
            rumble = NewSource("Rumble", true);
            rumble.clip = clipRumble;
            hiss = NewSource("Hiss", true);
            hiss.clip = clipHiss;
            oneShot = NewSource("Cues", false);
            ArPushButtonInteractable.AnyPressed += OnAnyButton;
        }

        void OnDestroy() { ArPushButtonInteractable.AnyPressed -= OnAnyButton; }

        void OnAnyButton(ArPushButtonInteractable b) { Play(clipClick, "click"); }

        AudioSource NewSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f; s.volume = 0f;
            return s;
        }

        float MasterVolume { get { return settings != null ? (settings.muted ? 0f : settings.volume) : 0.8f; } }

        void Update()
        {
            float master = MasterVolume;
            float target = 0f, hissTarget = 0f;
            if (simulation != null && simulation.IsRunning && router != null)
            {
                var c = router.Command;
                bool landing = simulation.Variant != null && simulation.Variant.kind == ArMissionKind.Landing;
                target = landing ? Mathf.Clamp01(c.Brake) * 0.8f : Mathf.Clamp01(Mathf.Max(0f, c.Throttle));
                hissTarget = landing ? Mathf.Clamp01(c.Brake) : 0f;
            }
            if (effects != null && effects.externalFlame >= 0f) target = simulation != null && simulation.IsRunning ? effects.externalFlame * 0.9f : 0f;
            rumbleLevel = Mathf.MoveTowards(rumbleLevel, target, Time.unscaledDeltaTime * 2f);
            Drive(rumble, rumbleLevel * 0.55f * master, 0.8f + 0.5f * rumbleLevel);
            Drive(hiss, hissTarget * 0.25f * master, 1f);
            if (oneShot != null) oneShot.volume = master;
        }

        static void Drive(AudioSource s, float volume, float pitch)
        {
            if (s == null) return;
            s.volume = volume; s.pitch = pitch;
            if (volume > 0.001f) { if (!s.isPlaying) s.Play(); }
            else if (s.isPlaying) s.Pause();
        }

        void Play(AudioClip clip, string caption)
        {
            CuesPlayed++;
            if (oneShot != null && clip != null && MasterVolume > 0.001f) oneShot.PlayOneShot(clip);
            if (captions != null && caption != "click") captions.ShowCaption("[" + caption + "]");
        }

        public void PlaySuccess() { Play(clipChime, "success chime"); }
        public void PlayFailure() { Play(clipBuzz, "warning tone"); }
        public void PlayTick() { Play(clipTick, "detent tick"); }
        public void PlayAlarm() { Play(clipAlarm, "alert tone"); }
        public void PlayExplosion() { ExplosionsPlayed++; Play(clipExplosion, "explosion"); }
        public void PlayLaunch() { if (captions != null) captions.ShowCaption("[engine ignition]"); CuesPlayed++; }

        // ------------------------------------------------------------------ synthesis
        static AudioClip MakeTone(string name, float seconds, float freq, float gain, float decay, bool saw = false)
        {
            int n = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * decay);
                float ph = t * freq;
                float v = saw ? 2f * (ph - Mathf.Floor(ph + 0.5f)) : Mathf.Sin(ph * Mathf.PI * 2f);
                data[i] = v * env * gain;
            }
            var c = AudioClip.Create(name, n, 1, SampleRate, false);
            c.SetData(data, 0);
            return c;
        }

        /// <summary>Procedural explosion: a low thump with a falling sub tone, a burst of filtered noise that darkens as it decays, and light crackle.</summary>
        static AudioClip MakeExplosion()
        {
            const float seconds = 2.4f;
            int n = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[n];
            var rng = new System.Random(23);
            float lp = 0f, lp2 = 0f, phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cut = Mathf.Lerp(0.55f, 0.04f, Mathf.Clamp01(t / 1.6f));
                lp += (noise - lp) * cut;
                lp2 += (lp - lp2) * 0.5f;
                float freq = Mathf.Lerp(95f, 32f, Mathf.Clamp01(t / 0.9f));
                phase += freq / SampleRate;
                float sub = Mathf.Sin(phase * Mathf.PI * 2f) * Mathf.Exp(-t * 1.6f) * 0.55f;
                float body = lp2 * Mathf.Exp(-t * 1.9f) * 1.5f;
                float crackle = (float)rng.NextDouble() > 0.9985f ? (float)(rng.NextDouble() - 0.5) * 1.2f * Mathf.Exp(-t * 1.2f) : 0f;
                float attack = Mathf.Clamp01(t / 0.004f);
                data[i] = Mathf.Clamp((sub + body + crackle) * attack, -1f, 1f) * 0.9f;
            }
            var c = AudioClip.Create("ArExplosion", n, 1, SampleRate, false);
            c.SetData(data, 0);
            return c;
        }

        static AudioClip MakeChime()
        {
            int n = Mathf.CeilToInt(0.9f * SampleRate);
            var data = new float[n];
            float[] f = { 660f, 880f, 1320f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float v = 0f;
                for (int k = 0; k < f.Length; k++)
                {
                    float start = k * 0.12f;
                    if (t < start) continue;
                    v += Mathf.Sin((t - start) * f[k] * Mathf.PI * 2f) * Mathf.Exp(-(t - start) * 4.5f) * 0.28f;
                }
                data[i] = v;
            }
            var c = AudioClip.Create("ArChime", n, 1, SampleRate, false);
            c.SetData(data, 0);
            return c;
        }

        static AudioClip MakeRumble()
        {
            const float seconds = 1.5f;
            int n = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[n];
            var rng = new System.Random(7);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * 0.06f;
                // whole-number cycles over the loop length keep the seam silent
                float low = Mathf.Sin(t / seconds * Mathf.PI * 2f * 60f) * 0.35f + Mathf.Sin(t / seconds * Mathf.PI * 2f * 90f) * 0.2f;
                data[i] = (lp * 1.4f + low) * 0.6f;
            }
            var c = AudioClip.Create("ArRumble", n, 1, SampleRate, false);
            c.SetData(data, 0);
            return c;
        }

        static AudioClip MakeHiss()
        {
            const float seconds = 1.0f;
            int n = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[n];
            var rng = new System.Random(11);
            float hp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                hp = 0.92f * (hp + noise - prev);
                prev = noise;
                data[i] = hp * 0.35f;
            }
            var c = AudioClip.Create("ArHiss", n, 1, SampleRate, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
