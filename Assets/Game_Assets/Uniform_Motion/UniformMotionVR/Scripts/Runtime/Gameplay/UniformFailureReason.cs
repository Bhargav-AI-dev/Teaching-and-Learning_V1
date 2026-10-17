namespace TeachingAndLearning.UniformMotionVR
{
    public enum UniformFailureReason { None, WrongTime, WrongMarker, MissedHit, WrongTarget, TemporalMiss, Timeout }

    public static class UniformFailureReasonText
    {
        public static string Describe(UniformFailureReason r)
        {
            switch (r)
            {
                case UniformFailureReason.WrongTime: return "The predicted travel time was not d / v.";
                case UniformFailureReason.WrongMarker: return "The marker was not at the target's future position.";
                case UniformFailureReason.MissedHit: return "The ball did not hit the target.";
                case UniformFailureReason.WrongTarget: return "The ball hit a different target.";
                case UniformFailureReason.TemporalMiss: return "The ball and target did not arrive at the same time.";
                case UniformFailureReason.Timeout: return "The run timed out.";
                default: return "Success.";
            }
        }
    }
}