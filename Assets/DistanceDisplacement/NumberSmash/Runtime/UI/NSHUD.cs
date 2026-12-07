using TMPro;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Small head-following HUD at the lower edge of the view, visible while walking. Three self-explanatory lines:
    ///   "Odometer (distance): 25 m"  /  "Blue arrow (displacement): 10 m West"  /  the task ("Go to window 15 and PUNCH it").
    /// While a question is open the numbers are concealed ("?") so the answer is not on screen. Observes the journey;
    /// never edits measurements. A hint strip appears under it only while a hint is showing.
    /// </summary>
    public sealed class NSHUD : MonoBehaviour
    {
        public GameObject root;
        public TMP_Text distanceText;
        public TMP_Text displacementText;
        public TMP_Text taskText;
        public TMP_Text hintText;
        [Tooltip("Optional strip holding the hint; shown only while a hint is visible.")]
        public GameObject hintRoot;

        NSJourneyTracker tracker;
        int drawnVersion = -1;
        bool concealed;
        bool drawnConcealed;
        float hintUntil;

        public bool Concealed { get { return concealed; } }

        public static string DistanceLine(NSJourneySnapshot s, bool hide)
        {
            return "Odometer (distance): " + (hide ? "?" : NSDirectionUtil.Metres(s.Distance, "0.#"));
        }

        public static string DisplacementLine(NSJourneySnapshot s, bool hide)
        {
            return "Blue arrow (displacement): " + (hide ? "?" : s.DisplacementText);
        }

        public void ShowHint(string text, Color color, float seconds)
        {
            if (hintText == null) return;
            hintText.text = text;
            hintText.color = color;
            hintUntil = Time.time + seconds;
            hintText.gameObject.SetActive(true);
            if (hintRoot != null) hintRoot.SetActive(true);
        }

        public void Bind(NSJourneyTracker journey)
        {
            tracker = journey;
            drawnVersion = -1;
        }

        public void SetVisible(bool visible) { if (root != null) root.SetActive(visible); }

        public void SetTask(string text) { if (taskText != null) taskText.text = text ?? ""; }

        /// <summary>Hide the numbers (a question is open) or show them again.</summary>
        public void SetConcealed(bool value) { concealed = value; }

        void LateUpdate()
        {
            if (hintText != null && hintText.gameObject.activeSelf && Time.time > hintUntil)
            {
                hintText.gameObject.SetActive(false);
                if (hintRoot != null) hintRoot.SetActive(false);
            }
            if (tracker == null) return;
            if (tracker.Version == drawnVersion && concealed == drawnConcealed) return;
            drawnVersion = tracker.Version;
            drawnConcealed = concealed;
            var s = tracker.Snapshot;
            if (distanceText != null) distanceText.text = DistanceLine(s, concealed);
            if (displacementText != null) displacementText.text = DisplacementLine(s, concealed);
        }
    }
}
