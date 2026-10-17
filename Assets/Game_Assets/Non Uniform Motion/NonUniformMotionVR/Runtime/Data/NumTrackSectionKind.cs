namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>What a stretch of track does. Only Station/Transfer/Lift/Return may drive the cart and only Brake may
    /// brake it; every other kind is pure gravity + resistance.</summary>
    public enum NumTrackSectionKind
    {
        Station = 0,
        Transfer = 1,
        Lift = 2,
        Climb = 3,
        Crest = 4,
        Descent = 5,
        Brake = 6,
        Rise = 7,
        Curve = 8,
        Hill = 9,
        Return = 10
    }
}