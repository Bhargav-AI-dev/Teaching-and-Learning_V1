using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Optional audio hooks. No clips are supplied with the project, so every slot may stay empty and the game
    /// stays silent without warnings. Assign clips in the Inspector to hear them.
    /// </summary>
    public sealed class VelocityAudioHooks : MonoBehaviour
    {
        [SerializeField] AudioSource source;
        [SerializeField, Range(0f, 1f)] float volume = 0.8f;
        public AudioClip selectionClip;
        public AudioClip rejectClip;
        public AudioClip warningClip;
        public AudioClip successClip;
        public AudioClip failureClip;
        public AudioClip pressClip;
        public AudioClip messageClip;

        VelocityGameEvents events;

        public void Initialize(VelocityGameEvents gameEvents)
        {
            Unsubscribe();
            events = gameEvents;
            if (events == null) return;
            events.TrainSelected += OnSelected;
            events.ActionRejected += OnRejected;
            events.LevelFailed += OnFailed;
            events.LevelSucceeded += OnSucceeded;
            events.HapticRequested += OnHaptic;
            events.MessagePosted += OnMessage;
        }

        void OnDestroy() { Unsubscribe(); }

        void Unsubscribe()
        {
            if (events == null) return;
            events.TrainSelected -= OnSelected;
            events.ActionRejected -= OnRejected;
            events.LevelFailed -= OnFailed;
            events.LevelSucceeded -= OnSucceeded;
            events.HapticRequested -= OnHaptic;
            events.MessagePosted -= OnMessage;
            events = null;
        }

        void OnSelected(VelocityTrainId id) { Play(selectionClip); }
        void OnRejected(VelocityRejection r) { Play(rejectClip); }
        void OnFailed(VelocityFailureReport r) { Play(failureClip); }
        void OnSucceeded(VelocitySuccessReport r) { Play(successClip); }
        void OnMessage(string m) { Play(messageClip); }
        void OnHaptic(VelocityHapticKind kind)
        {
            if (kind == VelocityHapticKind.Warning) Play(warningClip);
            else if (kind == VelocityHapticKind.Press) Play(pressClip);
        }

        public void Play(AudioClip clip)
        {
            if (clip == null || source == null) return;
            source.PlayOneShot(clip, volume);
        }
    }
}