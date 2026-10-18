// GuideBubble: the virtual guide's speech bubble. Short lines plus an optional voice clip (recorded VO can be dropped
// into the voice slots later; a soft blip plays otherwise).
using TMPro;
using UnityEngine;

namespace SpeedParcelSort
{
    public class GuideBubble : MonoBehaviour
    {
        public TMP_Text text;
        public AudioSource voice;
        public AudioClip blip;
        public string Current { get; private set; }

        public void Say(string line, AudioClip clip = null)
        {
            if (line == Current) return;
            Current = line;
            if (text) text.text = line;
            var c = clip != null ? clip : blip;
            if (voice && c && voice.isActiveAndEnabled) voice.PlayOneShot(c, clip != null ? 1f : 0.35f);
        }
    }
}