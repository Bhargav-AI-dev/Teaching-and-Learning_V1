using System.Collections.Generic;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>
    /// Owns the distance stones of one path. Stones sit every 'spacing' metres of ARC LENGTH (never
    /// straight-line distance), a little to one side so they do not block the walk.
    /// </summary>
    public sealed class PathMarkerSpawner : MonoBehaviour
    {
        public DDPath path;
        public float spacing = 5f;
        [Tooltip("Positive = left of the walking direction.")]
        public float sideOffset = 1.3f;
        public List<DistanceMarker> markers = new List<DistanceMarker>();

        public struct Slot { public float arc; public Vector3 position; public Quaternion rotation; }

        /// <summary>Where the stones go: arcs spacing, 2*spacing, ... up to the path length (inclusive within 1 cm).</summary>
        public static List<Slot> Layout(DDPath path, float spacing, float side)
        {
            var slots = new List<Slot>();
            for (float s = spacing; s <= path.Length + 0.01f; s += spacing)
            {
                float arc = Mathf.Min(s, path.Length);
                var left = path.LeftAt(arc);
                var tangent = path.TangentAt(arc);
                slots.Add(new Slot
                {
                    arc = Mathf.Round(s * 100f) / 100f,
                    position = path.PointAt(arc) + left * side,
                    // +Z along the walking direction: the number plate (on the -Z side) faces the approaching walker.
                    rotation = Quaternion.LookRotation(tangent, Vector3.up)
                });
            }
            return slots;
        }

        public void ResetMarkers(bool hidden = false)
        {
            foreach (var m in markers) if (m != null) m.ResetState(hidden);
        }

        /// <summary>Lights every stone whose arc value has been reached; returns the newly reached ones.</summary>
        public List<DistanceMarker> Reach(float shownArc)
        {
            var reached = new List<DistanceMarker>();
            foreach (var m in markers)
                if (m != null && !m.Reached && shownArc >= m.arcValue - 0.05f)
                {
                    m.SetReached(true);
                    reached.Add(m);
                }
            return reached;
        }
    }
}

