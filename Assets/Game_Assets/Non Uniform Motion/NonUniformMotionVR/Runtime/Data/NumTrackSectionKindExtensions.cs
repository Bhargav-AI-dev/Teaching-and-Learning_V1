namespace TeachingAndLearning.NonUniformMotionVR
{
    public static class NumTrackSectionKindExtensions
    {
        public static bool IsPowered(this NumTrackSectionKind k)
        {
            return k == NumTrackSectionKind.Station || k == NumTrackSectionKind.Transfer || k == NumTrackSectionKind.Lift || k == NumTrackSectionKind.Return;
        }

        public static bool IsBrake(this NumTrackSectionKind k) { return k == NumTrackSectionKind.Brake; }
    }
}