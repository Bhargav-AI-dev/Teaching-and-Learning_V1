using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Pooled explosion: three particle bursts (fireball, smoke, sparks), a handful of debris pieces flying out under gravity and a single
    /// light pulse (one rise and one fall, never a strobe). All objects are created once and reused, so a blast allocates nothing.
    /// </summary>
    public sealed class ArExplosionEffect : MonoBehaviour
    {
        public ParticleSystem fireball, smoke, sparks;
        public Light flash;
        public Transform[] debris = new Transform[0];
        public ArAccessibilitySettings settings;
        public float duration = 3.2f;
        public float flashPeak = 2.6f;
        public float flashRise = 0.12f;
        public float flashFall = 0.85f;
        public float debrisGravity = 9.8f;
        public int fireballBurst = 70, smokeBurst = 60, sparkBurst = 70;

        Vector3[] velocity = new Vector3[0];
        Vector3[] spin = new Vector3[0];
        float timer = -1f;
        float groundY;

        public bool IsPlaying { get { return timer >= 0f && timer < duration; } }
        public int PlayCount { get; private set; }
        public float Timer { get { return timer; } }
        public float FlashIntensity { get { return flash != null ? flash.intensity : 0f; } }
        public float MaxFlashRate { get; private set; }

        void Awake()
        {
            Prepare();
            Reset();
        }

        void Prepare()
        {
            if (velocity.Length != debris.Length) { velocity = new Vector3[debris.Length]; spin = new Vector3[debris.Length]; }
        }

        void Reset()
        {
            timer = -1f;
            if (flash != null) { flash.intensity = 0f; flash.enabled = false; }
            foreach (var d in debris) if (d != null) d.gameObject.SetActive(false);
        }

        /// <summary>Plays one blast at the world position. <paramref name="ground"/> is the world height of the ground under it.</summary>
        public void Play(Vector3 position, float ground, int seed)
        {
            Prepare();
            PlayCount++;
            transform.position = position;
            groundY = ground;
            float scale = settings != null && settings.reducedParticles ? 0.3f : 1f;
            Burst(fireball, position, Mathf.Max(6, Mathf.RoundToInt(fireballBurst * scale)));
            Burst(smoke, position, Mathf.Max(6, Mathf.RoundToInt(smokeBurst * scale)));
            Burst(sparks, position, Mathf.Max(6, Mathf.RoundToInt(sparkBurst * scale)));
            var rng = new System.Random(seed);
            for (int i = 0; i < debris.Length; i++)
            {
                if (debris[i] == null) continue;
                debris[i].gameObject.SetActive(true);
                debris[i].position = position + new Vector3((float)(rng.NextDouble() - 0.5) * 1.2f, (float)rng.NextDouble() * 0.8f, (float)(rng.NextDouble() - 0.5) * 1.2f);
                float az = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float up = 0.5f + (float)rng.NextDouble() * 0.5f;
                float speed = 9f + (float)rng.NextDouble() * 14f;
                velocity[i] = new Vector3(Mathf.Cos(az) * (1f - up * 0.5f), up, Mathf.Sin(az) * (1f - up * 0.5f)) * speed;
                spin[i] = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 540f;
            }
            if (flash != null)
            {
                flash.transform.position = position + Vector3.up * 3f;
                flash.enabled = true;
                flash.intensity = 0f;
            }
            timer = 0f;
        }

        static void Burst(ParticleSystem ps, Vector3 pos, int count)
        {
            if (ps == null) return;
            ps.transform.position = pos;
            ps.Clear(true);
            ps.Play(true);
            ps.Emit(count);
        }

        public void StopNow()
        {
            foreach (var ps in new[] { fireball, smoke, sparks }) if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Reset();
        }

        void Update()
        {
            if (timer < 0f) return;
            float dt = Time.deltaTime;
            float before = flash != null ? flash.intensity : 0f;
            timer += dt;
            if (timer >= duration) { Reset(); return; }
            float scale = settings != null && settings.reducedParticles ? 0.5f : 1f;
            if (flash != null)
            {
                float k = timer < flashRise ? timer / flashRise : Mathf.Exp(-(timer - flashRise) * (3.5f / Mathf.Max(0.05f, flashFall)));
                flash.intensity = flashPeak * scale * Mathf.Clamp01(k);
                if (dt > 1e-5f) MaxFlashRate = Mathf.Max(MaxFlashRate, Mathf.Abs(flash.intensity - before) / dt);
            }
            for (int i = 0; i < debris.Length; i++)
            {
                var d = debris[i];
                if (d == null || !d.gameObject.activeSelf) continue;
                velocity[i] += Vector3.down * debrisGravity * dt;
                d.position += velocity[i] * dt;
                d.Rotate(spin[i] * dt, Space.Self);
                if (d.position.y <= groundY + 0.2f) { velocity[i] = Vector3.zero; spin[i] = Vector3.zero; var p = d.position; p.y = groundY + 0.2f; d.position = p; }
            }
        }
    }
}