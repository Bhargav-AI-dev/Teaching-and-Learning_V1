using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Floor chevrons just ahead of the player pointing along the allowed travel direction (hidden when movement is locked).</summary>
    public sealed class NSRouteGuide : MonoBehaviour
    {
        public NSGuidedLocomotion locomotion;
        public Transform[] chevrons;
        public float firstOffset = 1.0f;
        public float spacing = 0.55f;
        public float height = 0.035f;
        public float floorY = 0f;
        public bool visible = true;

        void LateUpdate()
        {
            int dir = locomotion != null && visible ? locomotion.GuideDirection() : 0;
            if (chevrons == null) return;
            if (dir == 0 || locomotion.Tracker == null)
            {
                for (int i = 0; i < chevrons.Length; i++) if (chevrons[i] != null && chevrons[i].gameObject.activeSelf) chevrons[i].gameObject.SetActive(false);
                return;
            }
            double u = locomotion.Tracker.U;
            var c = locomotion.ConstraintProvider != null ? locomotion.ConstraintProvider(u) : NSMoveConstraint.Locked;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
            for (int i = 0; i < chevrons.Length; i++)
            {
                var t = chevrons[i];
                if (t == null) continue;
                double at = u + dir * (firstOffset + spacing * i);
                bool inside = c.IsLocked || (at >= c.Min - 1e-6 && at <= c.Max + 1e-6);
                if (!inside) { if (t.gameObject.activeSelf) t.gameObject.SetActive(false); continue; }
                if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                t.position = NSTrackGeometry.TrackPoint(at, floorY + height);
                t.rotation = Quaternion.LookRotation(NSTrackGeometry.TravelDirection(at, dir), Vector3.up);
                float s = 1f + 0.12f * Mathf.Sin(Time.time * 5f - i * 0.9f) * pulse;
                t.localScale = new Vector3(s, 1f, s);
            }
        }
    }
}
