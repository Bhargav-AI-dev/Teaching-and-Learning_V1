using System;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Where an instantaneous speed sample is taken and how its world card is titled.</summary>
    [Serializable]
    public sealed class NumCheckpointDefinition
    {
        public string id = "cp";
        public string title = "Checkpoint";
        public string subtitle = "";
        [Min(0f)] public float distance;
        public Color color = Color.white;

        public NumCheckpointDefinition Clone() { return (NumCheckpointDefinition)MemberwiseClone(); }
    }
}