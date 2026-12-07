using System.Collections;
using TMPro;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// The world-fixed QUESTION KIOSK: a big board on a stand that carries the mission card and the multiple-choice
    /// question panel. It NEVER follows the head: it is placed once when a new card or question starts - at
    /// START for level intros, or beside the track just ahead of the learner (on the inner side, over the non-walkable
    /// garden) facing back toward them - and stays there.
    /// </summary>
    public sealed class NSKiosk : MonoBehaviour
    {
        [Tooltip("The whole kiosk (stand + board); moved as one.")]
        public Transform root;
        public TMP_Text headerText;
        [Tooltip("Metres ahead of the learner along the track.")]
        public float ahead = 1.6f;
        [Tooltip("Metres to the inner side of the centreline (the lane is 1.5 m each side, so 1.9 puts it just past the lane).")]
        public float inward = 2.1f;
        public float growSeconds = 0.25f;
        public float floorY = 0f;
        [Tooltip("Mission card canvas: shares the 1.4 m slot with the question panel, so it is hidden while that is open.")]
        public Canvas missionCanvas;
        public NSDialog dialog;
        [Tooltip("While the instruction pop-up is open the kiosk's mission card is hidden (one instruction display at a time).")]
        public NSInstructionPopup popup;

        Coroutine grow;
        double lastU = double.NaN;
        int lastDir;

        /// <summary>Where the kiosk stands for a learner at u, facing travel direction dir.</summary>
        public static Vector3 PositionFor(double u, int dir, float ahead, float inward, float floorY)
        {
            var feet = NSTrackGeometry.TrackPoint(u, floorY);
            var forward = NSTrackGeometry.TravelDirection(u, dir == 0 ? 1 : dir);
            // perpendicular to the travel direction, toward the square's centre (also at corners, so the kiosk never
            // stands on the walkway of the side being entered)
            var inner = Vector3.Cross(Vector3.up, forward);
            var toCentre = new Vector3((float)NSTrackGeometry.CentreX, floorY, (float)NSTrackGeometry.CentreZ) - feet;
            if (Vector3.Dot(inner, toCentre) < 0f) inner = -inner;
            inner.Normalize();
            // near a corner, "ahead" could put the kiosk on the other side's walkway: slide it along the travel direction
            // (closest offset to 'ahead' first) until it stands clear of every lane
            float clear = NSTrackGeometry.LaneHalfWidth + 0.3f;
            var pos = feet + forward * ahead + inner * inward;
            for (int k = 1; k <= 80 && EdgeDistance(pos) < clear; k++)
            {
                float step = 0.1f * ((k + 1) / 2) * (k % 2 == 1 ? -1f : 1f);   // -0.1, +0.1, -0.2, +0.2 ...
                var candidate = feet + forward * (ahead + step) + inner * inward;
                if (EdgeDistance(candidate) >= clear) pos = candidate;
            }
            return pos;
        }

        /// <summary>Distance from a point inside the square to the nearest track centreline.</summary>
        static float EdgeDistance(Vector3 p)
        {
            float s = (float)NSTrackGeometry.SideLength;
            return Mathf.Min(Mathf.Min(p.x, s - p.x), Mathf.Min(p.z, s - p.z));
        }

        /// <summary>Places the kiosk beside the track for a learner at u (dir = the way they were going). No-op if already there.</summary>
        public void PlaceForTrack(double u, int dir)
        {
            if (root == null) return;
            if (!double.IsNaN(lastU) && System.Math.Abs(u - lastU) < 0.01 && dir == lastDir) return;
            lastU = u;
            lastDir = dir;
            var pos = PositionFor(u, dir, ahead, inward, floorY);
            var feet = NSTrackGeometry.TrackPoint(u, floorY);
            var face = pos - feet; face.y = 0f;   // the board's front (-Z side) faces the learner
            if (face.sqrMagnitude < 1e-4f) face = Vector3.forward;
            root.SetPositionAndRotation(pos, Quaternion.LookRotation(face.normalized, Vector3.up));
            if (grow != null) StopCoroutine(grow);
            if (isActiveAndEnabled) grow = StartCoroutine(Grow());
        }

        /// <summary>The fixed START spot (intros, level select, the final check).</summary>
        public void PlaceAtStart() { PlaceForTrack(0.0, 1); }

        IEnumerator Grow()
        {
            float t = 0f;
            while (t < growSeconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0.85f, 1f, t / growSeconds);
                root.localScale = Vector3.one * k;
                yield return null;
            }
            root.localScale = Vector3.one;
            grow = null;
        }

        void LateUpdate()
        {
            if (missionCanvas == null) return;
            bool busy = (dialog != null && dialog.root != null && dialog.root.activeInHierarchy)
                        || (popup != null && popup.IsOpen);
            if (missionCanvas.enabled == busy) missionCanvas.enabled = !busy;
        }

        public void SetHeader(string text) { if (headerText != null) headerText.text = text; }
    }
}
