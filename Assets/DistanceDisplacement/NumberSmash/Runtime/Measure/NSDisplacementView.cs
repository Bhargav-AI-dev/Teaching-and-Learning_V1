using TMPro;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Blue displacement arrow drawn straight from the round's origin to the current measured position (it may cross the
    /// non-walkable centre). Collapses to a blue dot at zero. The label shows magnitude and direction unless concealed.
    /// </summary>
    public sealed class NSDisplacementView : MonoBehaviour
    {
        [Tooltip("Flat strip mesh 1 m long along +Z with its pivot at the start.")]
        public Transform shaft;
        [Tooltip("Flat arrowhead mesh pointing +Z with its pivot at the base.")]
        public Transform head;
        public Transform dot;
        public TMP_Text label;
        public Transform viewer;
        public float floorY = 0f;
        public float height = 0.06f;
        public float shaftWidth = 0.16f;
        public float headLength = 0.55f;
        public float headWidth = 0.5f;

        NSJourneyTracker tracker;
        int drawnVersion = -1;
        bool concealed;
        bool drawnConcealed;

        public void Bind(NSJourneyTracker journey)
        {
            tracker = journey;
            drawnVersion = -1;
        }

        /// <summary>Hide the numeric label (prediction/answer tasks). The arrow itself stays visible as evidence.</summary>
        public void SetConcealed(bool value) { concealed = value; }

        /// <summary>Redraws now (editor screenshots, where LateUpdate does not run).</summary>
        public void Refresh()
        {
            if (tracker == null) return;
            drawnVersion = tracker.Version;
            drawnConcealed = concealed;
            Redraw(tracker.Snapshot);
            FaceLabel();
        }

        void FaceLabel()
        {
            if (label != null && viewer != null && label.gameObject.activeSelf)
            {
                var d = label.transform.position - viewer.position; d.y = 0f;
                if (d.sqrMagnitude > 1e-4f) label.transform.rotation = Quaternion.LookRotation(d, Vector3.up);
            }
        }

        void LateUpdate()
        {
            if (tracker == null) return;
            if (tracker.Version != drawnVersion || concealed != drawnConcealed)
            {
                drawnVersion = tracker.Version;
                drawnConcealed = concealed;
                Redraw(tracker.Snapshot);
            }
            FaceLabel();
        }

        void Redraw(NSJourneySnapshot s)
        {
            float y = floorY + height;
            Vector3 a = s.Origin(y);
            Vector3 b = s.Position(y);
            Vector3 d = b - a;
            float len = d.magnitude;
            bool zero = s.DisplacementMagnitude <= NSDirectionUtil.ZeroTolerance;

            if (dot != null)
            {
                dot.gameObject.SetActive(zero);
                dot.position = b + Vector3.up * 0.005f;
            }
            if (zero)
            {
                if (shaft != null) shaft.gameObject.SetActive(false);
                if (head != null) head.gameObject.SetActive(false);
            }
            else
            {
                var rot = Quaternion.LookRotation(d / len, Vector3.up);
                float hl = Mathf.Min(headLength, len * 0.5f);
                if (shaft != null)
                {
                    shaft.gameObject.SetActive(true);
                    shaft.SetPositionAndRotation(a, rot);
                    shaft.localScale = new Vector3(shaftWidth, 1f, Mathf.Max(0.001f, len - hl));
                }
                if (head != null)
                {
                    head.gameObject.SetActive(true);
                    head.SetPositionAndRotation(b - d / len * hl, rot);
                    head.localScale = new Vector3(headWidth, 1f, hl);
                }
            }
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.text = concealed ? "?" : s.DisplacementText;
                Vector3 mid = zero ? b : (a + b) * 0.5f;
                label.transform.position = mid + Vector3.up * 0.6f;
            }
        }
    }
}
