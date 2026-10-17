using UnityEngine;
using TMPro;

namespace DistanceDisplacement
{
    /// <summary>
    /// The instructor: subtitles are always on (the last line stays until the next one), optional voice clips
    /// play when assigned. Short "transient" lines (Stay on the path) return to the previous line afterwards.
    /// </summary>
    public sealed class InstructorVoice : MonoBehaviour
    {
        public TMP_Text subtitle;
        public AudioSource source;
        string lastLine = "";
        string transientRestore;
        float restoreAt = -1f;
        public string LastLine => lastLine;
        public int LinesSpoken { get; private set; }

        public void Say(string text, float transientSeconds = 0f, AudioClip clip = null)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (transientSeconds > 0f)
            {
                if (restoreAt < 0f) transientRestore = lastLine;
                restoreAt = Time.unscaledTime + transientSeconds;
                Show(text);
            }
            else
            {
                restoreAt = -1f;
                lastLine = text;
                Show(text);
            }
            if (clip != null && source != null) { source.Stop(); source.clip = clip; source.Play(); }
            LinesSpoken++;
            DDEventBus.RaiseSubtitle(text);
            Debug.Log("[DD voice] " + text);
        }

        void Show(string text) { if (subtitle != null) subtitle.text = text; }

        void Update()
        {
            if (restoreAt > 0f && Time.unscaledTime > restoreAt)
            {
                restoreAt = -1f;
                Show(transientRestore ?? lastLine);
            }
        }
    }
}
