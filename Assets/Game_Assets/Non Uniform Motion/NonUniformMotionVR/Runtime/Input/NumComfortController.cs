using System;
using System.Collections;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Comfort: acceleration-driven peripheral vignette (Off/Low/Medium/High), horizon stabilisation, capped banking,
    /// fade to black for resets and relocation, reduced-speed mode (time-scaled physics), audio and haptic intensity.
    /// </summary>
    public sealed class NumComfortController : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public NumCoasterController coaster;
        public NumRideRigFollower follower;
        public NumXRInteractionBinder xr;
        public NumProceduralRideAudio rideAudio;
        public Renderer vignette;
        public Renderer fade;
        public NumVignetteLevel vignetteLevel = NumVignetteLevel.Low;
        [Range(0f, 1f)] public float horizonStabilization = 0.6f;
        [Range(5f, 30f)] public float bankCap = 22f;
        public bool reducedSpeed;
        public float reducedTimeScale = 0.6f;
        [Range(0f, 1f)] public float audioVolume = 0.6f;
        [Range(0f, 1f)] public float hapticIntensity = 0.5f;

        MaterialPropertyBlock block;
        float vignetteAlpha, fadeAlpha;

        public float FadeAlpha => fadeAlpha;
        public float TimeScale => reducedSpeed ? reducedTimeScale : 1f;
        public event Action Changed;

        void Start() { Apply(); SetFade(0f); }

        public void Apply()
        {
            if (follower != null) follower.horizonStabilization = horizonStabilization;
            if (coaster != null) { coaster.visualBankCap = bankCap; coaster.timeScale = TimeScale; }
            if (xr != null) xr.hapticIntensity = hapticIntensity;
            if (rideAudio != null) rideAudio.volume = audioVolume;
            Changed?.Invoke();
        }

        public void CycleVignette() { vignetteLevel = (NumVignetteLevel)(((int)vignetteLevel + 1) % 4); Apply(); }
        public void ToggleReducedSpeed() { reducedSpeed = !reducedSpeed; Apply(); }
        public void CycleStabilization() { horizonStabilization = horizonStabilization >= 0.95f ? 0f : Mathf.Min(1f, horizonStabilization + 0.35f); Apply(); }
        public void CycleAudio() { audioVolume = audioVolume >= 0.95f ? 0f : Mathf.Min(1f, audioVolume + 0.3f); Apply(); }
        public void CycleHaptics() { hapticIntensity = hapticIntensity >= 0.95f ? 0f : Mathf.Min(1f, hapticIntensity + 0.5f); Apply(); }

        void Update()
        {
            float target = 0f;
            if (coaster != null && coaster.Running && !coaster.Paused && coaster.Simulation != null)
            {
                float a = Mathf.Abs(coaster.Simulation.State.acceleration);
                float k = vignetteLevel == NumVignetteLevel.Off ? 0f : vignetteLevel == NumVignetteLevel.Low ? 0.35f : vignetteLevel == NumVignetteLevel.Medium ? 0.6f : 0.85f;
                target = k * Mathf.Clamp01((a - 1.5f) / 6f);
            }
            vignetteAlpha = Mathf.MoveTowards(vignetteAlpha, target, Time.deltaTime * 1.5f);
            SetAlpha(vignette, vignetteAlpha);
        }

        void SetAlpha(Renderer r, float a)
        {
            if (r == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            bool on = a > 0.003f;
            if (r.enabled != on) r.enabled = on;
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, new Color(0f, 0f, 0f, a));
            r.SetPropertyBlock(block);
        }

        public void SetFade(float a) { fadeAlpha = Mathf.Clamp01(a); SetAlpha(fade, fadeAlpha); }

        /// <summary>Fade to black, run the action (relocation/reset), fade back in.</summary>
        public void FadeThrough(Action whileBlack, float duration = 0.35f)
        {
            if (!isActiveAndEnabled) { whileBlack?.Invoke(); return; }
            StartCoroutine(FadeRoutine(whileBlack, duration));
        }

        IEnumerator FadeRoutine(Action whileBlack, float duration)
        {
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime) { SetFade(t / duration); yield return null; }
            SetFade(1f);
            whileBlack?.Invoke();
            yield return null;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime) { SetFade(1f - t / duration); yield return null; }
            SetFade(0f);
        }
    }
}