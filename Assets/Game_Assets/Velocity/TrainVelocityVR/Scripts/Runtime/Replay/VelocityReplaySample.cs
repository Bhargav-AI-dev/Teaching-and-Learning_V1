using System;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>One fixed-interval sample of both trains (rail data, not transforms, is the source of truth).</summary>
    [Serializable]
    public struct VelocityReplaySample
    {
        public float time;
        public float distanceA;
        public float distanceB;
        public float speedA;
        public float speedB;
        public float targetA;
        public float targetB;
        public sbyte directionA;
        public sbyte directionB;
        public byte railA;
        public byte railB;
        public VelocityReplayFlags flags;

        public float SignedVelocityA => speedA * directionA;
        public float SignedVelocityB => speedB * directionB;
    }
}