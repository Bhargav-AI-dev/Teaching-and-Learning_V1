using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Exhaust flame, smoke trail and pad dust. Emission follows the lever input and the authoritative state; there is no flashing.
    /// Particle counts are bounded and scale down with the reduced-particles setting.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class ArRocketEffectsView : MonoBehaviour
    {
        public ArRocketSimulationController simulation;
        public ArControlInputRouter router;
        public ArAccessibilitySettings settings;
        public ArRocketView rocketView;
        public ParticleSystem launchFlame;
        public ParticleSystem[] boosterFlames = new ParticleSystem[0];
        public ParticleSystem launchSmoke;
        public ParticleSystem padDust;
        public ParticleSystem landingFlame;
        public ParticleSystem landingDust;
        public float maxFlameRate = 120f;
        public float maxSmokeRate = 60f;

        float flameLevel;
        /// <summary>Levels 1-2 have no lever: the flow sets the engine fire here (0..1). A negative value means use the lever input (Level 3).</summary>
        public float externalFlame = -1f;

        public float FlameLevel { get { return flameLevel; } }

        static void SetRate(ParticleSystem ps, float rate)
        {
            if (ps == null) return;
            var em = ps.emission;
            em.rateOverTime = rate;
            if (rate > 0.5f) { if (!ps.isPlaying) ps.Play(); }
            else if (ps.isPlaying) ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        public void StopAll()
        {
            foreach (var ps in new[] { launchFlame, launchSmoke, padDust, landingFlame, landingDust })
                if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            foreach (var ps in boosterFlames) if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            flameLevel = 0f;
        }

        void LateUpdate()
        {
            if (simulation == null || !simulation.IsPrepared || rocketView == null) return;
            if (rocketView.ActiveRocket != null && !rocketView.ActiveRocket.activeInHierarchy) { StopAll(); return; }
            float scale = settings != null && settings.reducedParticles ? 0.3f : 1f;
            bool landing = rocketView.IsLanding;
            bool live = simulation.IsRunning;
            var cmd = router != null ? router.Command : ArRocketControlCommand.Idle;
            float input = landing ? cmd.Brake : Mathf.Max(0f, cmd.Throttle);
            float target = live ? input : 0f;
            if (externalFlame >= 0f) target = externalFlame;
            // launch exhaust also glows faintly while the rocket is moving under power; retro-burn only with brake
            flameLevel = Mathf.MoveTowards(flameLevel, target, Time.deltaTime * 3f);

            if (!landing)
            {
                var rocket = rocketView.ActiveRocket;
                if (launchFlame != null && rocket != null) launchFlame.transform.position = rocket.transform.position + Vector3.up * 0.3f;
                for (int i = 0; i < boosterFlames.Length; i++)
                    if (boosterFlames[i] != null && rocket != null) boosterFlames[i].transform.position = rocket.transform.position + new Vector3(i == 0 ? -3.15f : 3.15f, 0.8f, -0.2f);
                SetRate(launchFlame, flameLevel * maxFlameRate * scale);
                foreach (var b in boosterFlames) SetRate(b, flameLevel * maxFlameRate * 0.5f * scale);
                float altitude = rocket != null ? rocket.transform.position.y - rocketView.Origin.y : 0f;
                if (launchSmoke != null && rocket != null) launchSmoke.transform.position = rocket.transform.position;
                SetRate(launchSmoke, flameLevel * maxSmokeRate * Mathf.Clamp01(1.4f - altitude / 25f) * scale);
                SetRate(padDust, flameLevel * 40f * Mathf.Clamp01(1.2f - altitude / 12f) * scale);
                SetRate(landingFlame, 0f); SetRate(landingDust, 0f);
            }
            else
            {
                var rocket = rocketView.ActiveRocket;
                float burn = live ? Mathf.Clamp01(cmd.Brake) : 0f;
                if (landingFlame != null && rocket != null) landingFlame.transform.position = rocket.transform.position + Vector3.up * 0.2f;
                SetRate(landingFlame, flameLevel * maxFlameRate * scale);
                float altitude = rocket != null ? rocket.transform.position.y - rocketView.Origin.y : 0f;
                if (landingDust != null) landingDust.transform.position = rocketView.Origin;
                SetRate(landingDust, burn * 45f * Mathf.Clamp01(1.3f - altitude / 10f) * scale);
                SetRate(launchFlame, 0f); SetRate(launchSmoke, 0f); SetRate(padDust, 0f);
                foreach (var b in boosterFlames) SetRate(b, 0f);
            }
        }
    }
}
