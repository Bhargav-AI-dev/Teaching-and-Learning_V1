namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Level 3: like Level 1 but to a very high top, a plunge to the very bottom, then a steady run (~21 s).</summary>
    public sealed class NumComplexRideLevelController : NumLevelController
    {
        public const string Bridge = "l3_bridge", Top = "l3_top", Bottom = "l3_bottom", Steady = "l3_steady";
        public override string RideDescription => "Bridge \u2192 VERY high top \u2192 plunge to the very bottom \u2192 steady run (about 21 s).";
    }
}