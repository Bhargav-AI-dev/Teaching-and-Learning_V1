namespace TeachingAndLearning.VelocityVR
{
    public static class VelocityTrainIdExtensions
    {
        public static VelocityTrainId Other(this VelocityTrainId id) { return id == VelocityTrainId.A ? VelocityTrainId.B : VelocityTrainId.A; }
        public static string DisplayName(this VelocityTrainId id) { return id == VelocityTrainId.A ? "Train A" : "Train B"; }
        public static string Letter(this VelocityTrainId id) { return id == VelocityTrainId.A ? "A" : "B"; }
    }
}