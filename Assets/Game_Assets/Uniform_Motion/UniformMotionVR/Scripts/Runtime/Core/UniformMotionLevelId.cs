namespace TeachingAndLearning.UniformMotionVR
{
    public enum UniformMotionLevelId
    {
        Level1StationaryTargets = 0,
        Level2ConstantVelocity = 1,
        Level3FutureInterception = 2
    }

    public static class UniformMotionLevelIdExtensions
    {
        public static int Number(this UniformMotionLevelId id) { return (int)id + 1; }
    }
}