using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Synthesised ride sound (no imported audio): wind that grows with speed, a low wheel rumble, a lift
    /// clack, and short confirmation / error tones. Mute and volume are comfort settings.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class NumProceduralRideAudio : MonoBehaviour
    {
        public NumCoasterController coaster;
        [Range(0f, 1f)] public float volume = 0.6f;
        public bool mute;

        volatile float speed, liftOn;
        volatile float toneFreq, toneTime, toneLength;
        float sampleRate = 48000f;
        uint noiseState = 22222;
        float lowNoise, phaseRumble, phaseTone, clackPhase;
        float smoothed;

        void Awake()
        {
            sampleRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000f;
            var src = GetComponent<AudioSource>();
            src.playOnAwake = true;
            src.loop = true;
            src.spatialBlend = 0f;
            if (!src.isPlaying) src.Play();
        }

        void OnEnable() { NumWorldButton.AnyPressed += OnButton; }
        void OnDisable() { NumWorldButton.AnyPressed -= OnButton; }
        void OnButton(NumWorldButton b) { Tone(1250f, 0.045f); }

        void Update()
        {
            float v = coaster != null && coaster.Running && !coaster.Paused ? coaster.Speed : 0f;
            speed = v;
            liftOn = coaster != null && coaster.CurrentSectionId == NumRideSimulation.LiftSectionId && v > 0.1f ? 1f : 0f;
        }

        public void PlayConfirm() { Tone(880f, 0.18f); }
        public void PlayError() { Tone(220f, 0.3f); }
        public void PlayCheckpoint() { Tone(660f, 0.12f); }

        void Tone(float f, float len) { toneFreq = f; toneLength = len; toneTime = 0f; }

        float Noise()
        {
            noiseState ^= noiseState << 13; noiseState ^= noiseState >> 17; noiseState ^= noiseState << 5;
            return (noiseState & 0xFFFF) / 32768f - 1f;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            float gain = mute ? 0f : volume;
            float v = speed;
            float dt = 1f / sampleRate;
            for (int i = 0; i < data.Length; i += channels)
            {
                smoothed += (v - smoothed) * 0.0005f;
                float n = Noise();
                lowNoise += (n - lowNoise) * Mathf.Clamp01(0.02f + smoothed * 0.004f);
                float wind = lowNoise * Mathf.Clamp01(smoothed / 20f) * 0.5f;
                phaseRumble += (30f + smoothed * 4f) * dt;
                float rumble = Mathf.Sin(phaseRumble * 2f * Mathf.PI) * Mathf.Clamp01(smoothed / 12f) * 0.15f;
                float clack = 0f;
                if (liftOn > 0.5f)
                {
                    clackPhase += 6f * dt;
                    if (clackPhase > 1f) clackPhase -= 1f;
                    clack = clackPhase < 0.01f ? n * 0.4f : 0f;
                }
                float tone = 0f;
                if (toneTime < toneLength)
                {
                    phaseTone += toneFreq * dt;
                    tone = Mathf.Sin(phaseTone * 2f * Mathf.PI) * 0.25f * (1f - toneTime / toneLength);
                    toneTime += dt;
                }
                float s = (wind + rumble + clack + tone) * gain;
                for (int c = 0; c < channels; c++) data[i + c] = s;
            }
        }
    }
}