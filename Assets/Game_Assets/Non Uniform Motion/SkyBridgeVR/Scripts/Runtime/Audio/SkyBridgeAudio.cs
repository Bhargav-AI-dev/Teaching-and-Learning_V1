using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Lesson sounds. Uses the imported CC0 clips when the builder assigned them; otherwise short tones synthesised
    /// once at start (no files needed). Every sound is paired with text or a visual change, never sound alone.
    /// </summary>
    public sealed class SkyBridgeAudio : MonoBehaviour
    {
        public AudioSource source;
        public AudioClip key, confirm, build, success, error, collapse, lifeEarned, crack;
        public AudioClip[] planks = new AudioClip[0];
        [Range(0f, 1f)] public float volume = 0.7f;

        readonly System.Random pick = new System.Random(3);

        void Awake()
        {
            if (source == null) source = GetComponent<AudioSource>();
            if (key == null) key = Tone("sb_key", 880f, 0.05f, 0.25f, 0f);
            if (confirm == null) confirm = Tone("sb_confirm", 660f, 0.12f, 0.3f, 220f);
            if (build == null) build = Tone("sb_build", 330f, 0.5f, 0.25f, 330f);
            if (success == null) success = Tone("sb_success", 523f, 0.45f, 0.3f, 262f);
            if (error == null) error = Tone("sb_error", 180f, 0.35f, 0.35f, -60f);
            if (collapse == null) collapse = Noise("sb_collapse", 1.4f, 0.45f);
            if (lifeEarned == null) lifeEarned = Tone("sb_life", 784f, 0.4f, 0.3f, 392f);
            if (crack == null) crack = Crack("sb_crack");
            if (planks == null || planks.Length == 0) planks = new[] { Knock("sb_plank1", 260f, 1), Knock("sb_plank2", 310f, 2), Knock("sb_plank3", 360f, 3) };
        }

        /// <summary>A hollow wooden "tock": a quickly damped low tone with a click of noise.</summary>
        static AudioClip Knock(string name, float hz, int seed)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(rate * 0.09f);
            var data = new float[n];
            var r = new System.Random(seed);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate;
                float body = Mathf.Sin(2f * Mathf.PI * hz * t) * Mathf.Exp(-t * 55f) + 0.5f * Mathf.Sin(2f * Mathf.PI * hz * 2.7f * t) * Mathf.Exp(-t * 90f);
                float click = (float)(r.NextDouble() * 2 - 1) * Mathf.Exp(-t * 400f);
                data[i] = (body * 0.5f + click * 0.35f);
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Splintering wood: sharp noise bursts.</summary>
        static AudioClip Crack(string name)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(rate * 0.45f);
            var data = new float[n];
            var r = new System.Random(9);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate;
                float bursts = Mathf.Exp(-t * 12f) + 0.7f * Mathf.Exp(-Mathf.Max(0f, t - 0.12f) * 30f) * (t > 0.12f ? 1f : 0f)
                             + 0.5f * Mathf.Exp(-Mathf.Max(0f, t - 0.25f) * 30f) * (t > 0.25f ? 1f : 0f);
                data[i] = (float)(r.NextDouble() * 2 - 1) * 0.5f * bursts;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Play(SkyBridgeSound sound)
        {
            if (source == null) return;
            AudioClip c;
            switch (sound)
            {
                case SkyBridgeSound.Key: c = key; break;
                case SkyBridgeSound.Confirm: c = confirm; break;
                case SkyBridgeSound.Build: c = build; break;
                case SkyBridgeSound.Success: c = success; break;
                case SkyBridgeSound.Error: c = error; break;
                case SkyBridgeSound.Collapse: c = collapse; break;
                case SkyBridgeSound.Crack: c = crack; break;
                case SkyBridgeSound.Plank:
                    if (planks == null || planks.Length == 0) return;
                    source.PlayOneShot(planks[pick.Next(planks.Length)], volume * 0.8f);
                    return;
                default: c = lifeEarned; break;
            }
            if (c != null) source.PlayOneShot(c, volume);
        }

        static AudioClip Tone(string name, float hz, float seconds, float amp, float glide)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(rate * seconds);
            var data = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = hz + glide * t;
                phase += 2 * System.Math.PI * f / rate;
                float env = Mathf.Min(1f, t * 40f) * (1f - t);
                data[i] = (float)System.Math.Sin(phase) * amp * env;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Noise(string name, float seconds, float amp)
        {
            const int rate = 22050;
            int n = Mathf.CeilToInt(rate * seconds);
            var data = new float[n];
            var r = new System.Random(5);
            float low = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                low = Mathf.Lerp(low, (float)(r.NextDouble() * 2 - 1), 0.08f);
                data[i] = low * amp * (1f - t) * Mathf.Min(1f, t * 30f);
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
