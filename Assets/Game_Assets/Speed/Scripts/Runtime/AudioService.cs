// AudioService: 2D UI sounds plus a small pool of 3D sources for bins, belts and throws. Clips are synthesised WAVs.
using UnityEngine;

namespace SpeedParcelSort
{
    public class AudioService : MonoBehaviour
    {
        public static AudioService Instance;
        public AudioClip click, chime, buzz, whoosh, countdown, go, fanfare, missed, deny, blip;
        public AudioSource ui;
        public AudioSource[] spatial;
        int next;

        void Awake() { Instance = this; }

        public static void UI(AudioClip clip, float volume = 1f)
        {
            if (Instance == null || clip == null || Instance.ui == null) return;
            Instance.ui.PlayOneShot(clip, volume);
        }

        public static void At(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            if (Instance == null || clip == null || Instance.spatial == null || Instance.spatial.Length == 0) return;
            var s = Instance.spatial[Instance.next++ % Instance.spatial.Length];
            if (s == null) return;
            s.transform.position = position;
            s.pitch = pitch;
            s.PlayOneShot(clip, volume);
        }
    }
}