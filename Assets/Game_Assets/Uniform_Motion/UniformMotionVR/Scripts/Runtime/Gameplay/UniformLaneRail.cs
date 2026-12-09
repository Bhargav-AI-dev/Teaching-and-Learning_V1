using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>The straight measured rail and its metre ruler. Ruler 0 m is the left end (or the right end when the
    /// ruler is reversed); positive velocity always points toward larger ruler numbers.</summary>
    public sealed class UniformLaneRail : MonoBehaviour
    {
        [SerializeField] internal Transform laneRoot;
        [SerializeField] internal Transform[] depthFollowers = new Transform[0];
        [SerializeField] internal Transform leftEnd;
        [SerializeField] internal Transform launcherMuzzle;
        [SerializeField] internal float length = 12f;
        [SerializeField] internal TextMeshPro[] rulerLabels = new TextMeshPro[0];
        [SerializeField] internal TextMeshPro directionCaption;
        [SerializeField] internal float baseDepth = 9f;

        bool reversed;
        float depthOffset;

        public bool Reversed => reversed;
        public float Length => length;
        public Vector3 Right => laneRoot != null ? laneRoot.right : Vector3.right;

        public UniformLaneGeometry Geometry
        {
            get
            {
                Vector3 left = leftEnd.position;
                Vector3 zero = reversed ? left + Right * length : left;
                return new UniformLaneGeometry(launcherMuzzle.position, zero, reversed ? -Right : Right, length);
            }
        }

        /// <summary>The geometry the lane would have after Configure(reverse, offset), without moving anything
        /// (used to validate planned challenges before they are played).</summary>
        public UniformLaneGeometry GeometryFor(bool reverse, float offset)
        {
            Vector3 shift = Vector3.zero;
            if (laneRoot != null)
            {
                var local = new Vector3(0f, 0f, offset - depthOffset);
                shift = laneRoot.parent != null ? laneRoot.parent.TransformVector(local) : local;
            }
            Vector3 left = leftEnd.position + shift;
            Vector3 zero = reverse ? left + Right * length : left;
            return new UniformLaneGeometry(launcherMuzzle.position, zero, reverse ? -Right : Right, length);
        }

        public Vector3 WorldPoint(float coordinate) { return Geometry.WorldPoint(coordinate); }
        public float Coordinate(Vector3 world) { return Geometry.Coordinate(world); }

        /// <summary>Lays the lane out for a variant (only called between runs, while targets are hidden).</summary>
        public void Configure(bool reverse, float offset)
        {
            reversed = reverse;
            depthOffset = offset;
            if (laneRoot != null)
            {
                Vector3 p = laneRoot.localPosition;
                p.z = baseDepth + offset;
                laneRoot.localPosition = p;
            }
            for (int i = 0; i < depthFollowers.Length; i++)
            {
                if (depthFollowers[i] == null) continue;
                Vector3 q = depthFollowers[i].localPosition;
                q.z = baseDepth + offset;
                depthFollowers[i].localPosition = q;
            }
            for (int i = 0; i < rulerLabels.Length; i++)
            {
                if (rulerLabels[i] == null) continue;
                int value = reversed ? Mathf.RoundToInt(length) - i : i;
                rulerLabels[i].text = value == 0 ? "0 m" : value.ToString();
            }
            if (directionCaption != null) directionCaption.text = reversed ? "\u2190 + direction (ruler counts right to left)" : "+ direction \u2192";
        }
    }
}