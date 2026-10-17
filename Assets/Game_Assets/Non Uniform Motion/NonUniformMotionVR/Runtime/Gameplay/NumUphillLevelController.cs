namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Level 1: straight bridge (launch), a sudden rise, a 5 s high-speed drop, then a climb to a stop (~15 s).</summary>
    public sealed class NumUphillLevelController : NumLevelController
    {
        public const string Bridge = "l1_bridge", Top = "l1_top", Bottom = "l1_bottom", Climb = "l1_climb";
        public override string RideDescription => "Straight bridge \u2192 sudden rise \u2192 5 s high-speed drop \u2192 climb and stop (about 15 s).";
    }
}