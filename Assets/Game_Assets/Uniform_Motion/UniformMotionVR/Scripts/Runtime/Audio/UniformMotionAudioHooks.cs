using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Optional sound hooks. No audio was supplied, so every clip slot is empty and the game stays silent
    /// (safe fallback): assign clips here to add sound without touching gameplay code.</summary>
    public sealed class UniformMotionAudioHooks : MonoBehaviour
    {
        [SerializeField] internal AudioSource source;
        [SerializeField] internal AudioClip launch;
        [SerializeField] internal AudioClip hit;
        [SerializeField] internal AudioClip miss;
        [SerializeField] internal AudioClip success;
        [SerializeField] internal AudioClip failure;
        [SerializeField] internal AudioClip levelComplete;
        [SerializeField] internal AudioClip click;

        UniformMotionGameEvents events;

        public void Initialize(UniformMotionGameEvents gameEvents)
        {
            if (events != null) events.AudioRequested -= Play;
            events = gameEvents;
            if (events != null) events.AudioRequested += Play;
        }

        void OnDestroy() { if (events != null) events.AudioRequested -= Play; }

        public void Play(UniformAudioCue cue)
        {
            AudioClip clip;
            switch (cue)
            {
                case UniformAudioCue.Launch: clip = launch; break;
                case UniformAudioCue.Hit: clip = hit; break;
                case UniformAudioCue.Miss: clip = miss; break;
                case UniformAudioCue.Success: clip = success; break;
                case UniformAudioCue.Failure: clip = failure; break;
                case UniformAudioCue.LevelComplete: clip = levelComplete; break;
                default: clip = click; break;
            }
            if (clip != null && source != null) source.PlayOneShot(clip);
        }
    }
}