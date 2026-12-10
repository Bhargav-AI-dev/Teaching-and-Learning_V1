using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// The free-fall feel: rushing wind (a synthesised noise loop that rises with speed) and speed streaks
    /// (world-space particles below the camera, stretched by the camera's own motion, so they rush past upward as the
    /// player falls). Nothing here moves or rotates the camera.
    /// </summary>
    public sealed class SkyBridgeFallEffects : MonoBehaviour
    {
        public ParticleSystem streaks;
        public AudioSource wind;
        public float maxStreakRate = 260f;

        float target, level;

        void Awake()
        {
            if (wind != null)
            {
                if (wind.clip == null) wind.clip = WindLoop();
                wind.loop = true;
                wind.playOnAwake = false;
                wind.volume = 0f;
            }
            SetRate(0f);
        }

        /// <summary>0 = still … 1 = full speed.</summary>
        public void SetIntensity(float k)
        {
            target = Mathf.Clamp01(k);
            SetRate(maxStreakRate * target);
            if (streaks != null && target > 0f && !streaks.isPlaying) streaks.Play();
            if (wind != null && target > 0f && !wind.isPlaying) wind.Play();
        }

        public void Stop()
        {
            target = level = 0f;
            SetRate(0f);
            if (streaks != null) streaks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (wind != null) { wind.volume = 0f; wind.Stop(); }
        }

        void SetRate(float r)
        {
            if (streaks == null) return;
            var e = streaks.emission;
            e.rateOverTime = r;
        }

        void Update()
        {
            level = Mathf.MoveTowards(level, target, 2.5f * Time.unscaledDeltaTime);
            if (wind == null) return;
            wind.volume = 0.75f * level;
            wind.pitch = 0.7f + 0.7f * level;
        }

        static AudioClip WindLoop()
        {
            const int rate = 22050;
            int n = rate * 2;
            var data = new float[n];
            var r = new System.Random(11);
            float low = 0f, lower = 0f;
            for (int i = 0; i < n; i++)
            {
                low = Mathf.Lerp(low, (float)(r.NextDouble() * 2 - 1), 0.12f);
                lower = Mathf.Lerp(lower, low, 0.05f);
                float gust = 0.6f + 0.4f * Mathf.Sin(i * 2f * Mathf.PI / n * 3f);
                data[i] = (low * 0.5f + lower * 1.6f) * gust;
            }
            // seamless loop: cross-fade the ends
            const int fade = 2000;
            for (int i = 0; i < fade; i++)
            {
                float t = (float)i / fade;
                data[i] = data[i] * t + data[n - fade + i] * (1f - t);
            }
            var clip = AudioClip.Create("sb_wind", n - fade, 1, rate, false);
            var trimmed = new float[n - fade];
            System.Array.Copy(data, trimmed, n - fade);
            clip.SetData(trimmed, 0);
            return clip;
        }
    }
}
