using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Plays the synthesised lesson sounds: 2D UI cues and a small pool of 3D sources for glass breaks.</summary>
    public sealed class NSAudioBank : MonoBehaviour
    {
        public AudioSource uiSource;
        public AudioSource[] spatialSources;
        [Range(0f, 1f)] public float volume = 0.9f;

        AudioClip shatter, crack, correct, wrong, click, success, chime;
        int nextSpatial;
        bool muted;

        void Awake()
        {
            shatter = NSAudioSynth.GlassShatter();
            crack = NSAudioSynth.Crack();
            correct = NSAudioSynth.Correct();
            wrong = NSAudioSynth.Wrong();
            click = NSAudioSynth.Click();
            success = NSAudioSynth.Success();
            chime = NSAudioSynth.Chime();
        }

        void OnDestroy()
        {
            DestroyClip(shatter); DestroyClip(crack); DestroyClip(correct); DestroyClip(wrong); DestroyClip(click); DestroyClip(success); DestroyClip(chime);
        }

        static void DestroyClip(AudioClip c) { if (c != null) Destroy(c); }

        public bool Muted
        {
            get { return muted; }
            set { muted = value; }
        }

        public void PlayShatter(Vector3 position) { PlayShatter(position, 1f); }

        /// <summary>Layered glass smash at the window; louder and slightly lower for harder punches (power 1..2).</summary>
        public void PlayShatter(Vector3 position, float power)
        {
            PlaySpatial(shatter, position, Mathf.Clamp(0.85f + 0.15f * power, 0.85f, 1.2f), Random.Range(0.97f, 1.05f) - 0.05f * (power - 1f));
        }

        /// <summary>Small crack for a punch that was too soft.</summary>
        public void PlayCrack(Vector3 position) { PlaySpatial(crack, position, 0.7f, Random.Range(0.95f, 1.1f)); }

        void PlaySpatial(AudioClip clip, Vector3 position, float gain, float pitch)
        {
            if (muted || clip == null) return;
            if (spatialSources == null || spatialSources.Length == 0) { PlayUi(clip); return; }
            var s = spatialSources[nextSpatial];
            nextSpatial = (nextSpatial + 1) % spatialSources.Length;
            if (s == null) return;
            s.transform.position = position;
            s.pitch = pitch;
            s.PlayOneShot(clip, Mathf.Min(1f, volume * gain));
        }

        public void PlayCorrect() { PlayUi(correct); }
        public void PlayWrong() { PlayUi(wrong); }
        public void PlayClick() { PlayUi(click); }
        public void PlaySuccess() { PlayUi(success); }
        /// <summary>Soft chime when an instruction pop-up appears.</summary>
        public void PlayPopup() { PlayUi(chime); }

        void PlayUi(AudioClip clip)
        {
            if (muted || clip == null || uiSource == null) return;
            uiSource.PlayOneShot(clip, volume);
        }
    }
}
