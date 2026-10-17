using System;

namespace TeachingAndLearning.VelocityVR
{
    public enum VelocityRailAnchorKind { Station, Checkpoint, Crossing, DangerZone, Signal }

    /// <summary>A named point or zone on a rail, measured in real metres from the rail origin.</summary>
    [Serializable]
    public struct VelocityRailAnchor
    {
        public string name;
        public VelocityRailAnchorKind kind;
        public float distance;
        public float halfWidth;

        public VelocityRailAnchor(string name, VelocityRailAnchorKind kind, float distance, float halfWidth)
        {
            this.name = name; this.kind = kind; this.distance = distance; this.halfWidth = halfWidth;
        }

        public float Start => distance - halfWidth;
        public float End => distance + halfWidth;
    }
}