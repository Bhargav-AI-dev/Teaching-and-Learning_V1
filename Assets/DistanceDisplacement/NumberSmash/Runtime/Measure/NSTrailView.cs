using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Orange path of the accepted route. Each leg (a run in one direction) is its own line; legs that retrace earlier legs are drawn
    /// as parallel offset strips. Chevrons along each leg show the direction of travel. In the REVEAL each leg carries a floating
    /// length tag ("15 m", "10 m") so the learner can add them up. Redraws only when the journey changes.
    /// </summary>
    public sealed class NSTrailView : MonoBehaviour
    {
        public LineRenderer lineTemplate;
        public Transform chevronTemplate;
        public TMP_Text countTagTemplate;
        public int maxLegs = 8;
        public int maxChevrons = 40;
        public int maxTags = 4;
        public float floorY = 0f;
        public float height = 0.03f;
        public float overlapOffset = 0.16f;
        public float chevronSpacing = 2.0f;
        public Transform viewer;

        NSJourneyTracker tracker;
        int drawnVersion = -1;
        readonly List<LineRenderer> lines = new List<LineRenderer>();
        readonly List<Transform> chevrons = new List<Transform>();
        readonly List<TMP_Text> tags = new List<TMP_Text>();
        readonly List<Vector3> points = new List<Vector3>(16);
        readonly List<double> scratch = new List<double>(8);
        readonly Vector3[] buffer = new Vector3[16];
        float pulseUntil;
        bool showLengths;

        /// <summary>Reveal: a "15 m" tag floats over every leg (off while walking and answering).</summary>
        public void SetShowLengths(bool value)
        {
            if (showLengths == value) return;
            showLengths = value;
            drawnVersion = -1;
        }

        void Awake() { EnsurePool(); }

        bool pooled;

        void EnsurePool()
        {
            if (pooled) return;
            pooled = true;
            if (lineTemplate != null)
            {
                lineTemplate.gameObject.SetActive(false);
                for (int i = 0; i < maxLegs; i++)
                {
                    var l = Instantiate(lineTemplate, transform);
                    l.name = "Leg " + i;
                    l.positionCount = 0;
                    l.gameObject.SetActive(false);
                    lines.Add(l);
                }
            }
            if (chevronTemplate != null)
            {
                chevronTemplate.gameObject.SetActive(false);
                for (int i = 0; i < maxChevrons; i++)
                {
                    var c = Instantiate(chevronTemplate, transform);
                    c.name = "Chevron " + i;
                    c.gameObject.SetActive(false);
                    chevrons.Add(c);
                }
            }
            if (countTagTemplate != null)
            {
                countTagTemplate.gameObject.SetActive(false);
                for (int i = 0; i < maxTags; i++)
                {
                    var t = Instantiate(countTagTemplate, transform);
                    t.name = "Leg length tag " + i;
                    t.gameObject.SetActive(false);
                    tags.Add(t);
                }
            }
        }

        public void Bind(NSJourneyTracker journey)
        {
            tracker = journey;
            drawnVersion = -1;
        }

        /// <summary>Redraws now (editor screenshots, where LateUpdate does not run).</summary>
        public void Refresh()
        {
            EnsurePool();
            if (tracker == null) return;
            drawnVersion = tracker.Version;
            Redraw();
            FaceTags();
        }

        void FaceTags()
        {
            if (viewer == null) return;
            for (int i = 0; i < tags.Count; i++)
                if (tags[i].gameObject.activeSelf)
                {
                    var d = tags[i].transform.position - viewer.position; d.y = 0f;
                    if (d.sqrMagnitude > 1e-4f) tags[i].transform.rotation = Quaternion.LookRotation(d, Vector3.up);
                }
        }

        /// <summary>Briefly widens the path (wrong answer: "look at the path").</summary>
        public void Pulse(float seconds = 2f) { pulseUntil = Time.time + seconds; }

        void LateUpdate()
        {
            float widthScale = Time.time < pulseUntil ? 1.6f + 0.4f * Mathf.Sin(Time.time * 10f) : 1f;
            for (int i = 0; i < lines.Count; i++) if (lines[i].gameObject.activeSelf) lines[i].widthMultiplier = (lineTemplate != null ? lineTemplate.widthMultiplier : 0.08f) * widthScale;
            FaceTags();
            if (tracker == null || tracker.Version == drawnVersion) return;
            drawnVersion = tracker.Version;
            Redraw();
        }

        void Redraw()
        {
            var legs = tracker.Legs;
            int chevronIndex = 0, tagIndex = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                if (i >= legs.Count || legs[i].Length < 1e-4)
                {
                    if (line.gameObject.activeSelf) line.gameObject.SetActive(false);
                    continue;
                }
                var leg = legs[i];
                NSTrackGeometry.PathPoints(leg.StartU, leg.EndU, floorY + height + 0.004f * i, points, scratch);
                int count = Mathf.Min(points.Count, buffer.Length);
                float offset = leg.Overlap * overlapOffset;
                for (int p = 0; p < count; p++)
                {
                    double u = p == 0 ? leg.StartU : (p == count - 1 ? leg.EndU : scratch[p - 1]);
                    buffer[p] = points[p] - NSTrackGeometry.OutwardAt(u) * offset;
                }
                line.positionCount = count;
                line.SetPositions(buffer);
                if (!line.gameObject.activeSelf) line.gameObject.SetActive(true);

                // chevrons along the leg
                for (double s = chevronSpacing * 0.5; s < leg.Length - 0.15 && chevronIndex < chevrons.Count; s += chevronSpacing)
                {
                    double u = leg.StartU + leg.Direction * s;
                    var c = chevrons[chevronIndex++];
                    c.position = NSTrackGeometry.TrackPoint(u, floorY + height + 0.006f) - NSTrackGeometry.OutwardAt(u) * offset;
                    c.rotation = Quaternion.LookRotation(NSTrackGeometry.TravelDirection(u, leg.Direction), Vector3.up);
                    if (!c.gameObject.activeSelf) c.gameObject.SetActive(true);
                }

                if (showLengths && tagIndex < tags.Count && leg.Length > 0.3)
                {
                    var t = tags[tagIndex++];
                    double mid = (leg.StartU + leg.EndU) * 0.5;
                    t.text = NSDirectionUtil.Metres(leg.Length, "0.#");
                    // retraced legs float a little higher so two tags never overlap
                    t.transform.position = NSTrackGeometry.TrackPoint(mid, floorY + 0.7f + 0.45f * leg.Overlap) - NSTrackGeometry.OutwardAt(mid) * (offset + 0.15f);
                    if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                }
            }
            for (int i = chevronIndex; i < chevrons.Count; i++) if (chevrons[i].gameObject.activeSelf) chevrons[i].gameObject.SetActive(false);
            for (int i = tagIndex; i < tags.Count; i++) if (tags[i].gameObject.activeSelf) tags[i].gameObject.SetActive(false);
        }
    }
}
