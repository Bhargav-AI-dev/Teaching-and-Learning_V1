namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Level 2: the reference course - lift, crest, big drop, brake zone, curve, another hill (~20 s).</summary>
    public sealed class NumDownhillLevelController : NumLevelController
    {
        public const string Climb = "l2_climb", Crest = "l2_crest", Downhill = "l2_downhill", Curve = "l2_curve", Hill = "l2_hill";
        public override string RideDescription => "Lift \u2192 crest \u2192 big drop \u2192 brake zone \u2192 curve \u2192 another hill (about 20 s).";
    }
}