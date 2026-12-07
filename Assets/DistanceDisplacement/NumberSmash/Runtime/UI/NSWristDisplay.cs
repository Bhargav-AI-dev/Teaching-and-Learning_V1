using TMPro;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// A big orange ODOMETER floating above the left glove, so the distance is always in view while walking ("?" while a
    /// question is open). Observes the journey; never edits it.
    /// </summary>
    public sealed class NSWristDisplay : MonoBehaviour
    {
        public TMP_Text odometerText;
        public TMP_Text hintText;
        public Transform viewer;

        NSJourneyTracker tracker;
        int drawnVersion = -1;
        bool concealed, drawnConcealed;
        float hintUntil;

        public void Bind(NSJourneyTracker journey) { tracker = journey; drawnVersion = -1; }
        public void SetConcealed(bool value) { concealed = value; }

        public void ShowHint(string text, float seconds)
        {
            if (hintText == null) return;
            hintText.text = text;
            hintUntil = Time.time + seconds;
            hintText.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (viewer != null)
            {
                var d = transform.position - viewer.position;
                if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d, Vector3.up);
            }
            if (hintText != null && hintText.gameObject.activeSelf && Time.time > hintUntil) hintText.gameObject.SetActive(false);
            if (tracker == null || odometerText == null) return;
            if (tracker.Version == drawnVersion && concealed == drawnConcealed) return;
            drawnVersion = tracker.Version; drawnConcealed = concealed;
            odometerText.text = "ODOMETER (distance)\n<size=150%>" + (concealed ? "?" : NSDirectionUtil.Metres(tracker.Distance, "0.#")) + "</size>";
        }
    }
}
