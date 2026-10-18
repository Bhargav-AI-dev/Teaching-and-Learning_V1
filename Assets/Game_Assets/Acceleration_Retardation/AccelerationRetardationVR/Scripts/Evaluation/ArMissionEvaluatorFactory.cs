using System;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Creates the evaluator that matches a mission kind.</summary>
    public static class ArMissionEvaluatorFactory
    {
        public static ArIMissionEvaluator Create(ArMissionKind kind)
        {
            switch (kind)
            {
                case ArMissionKind.Acceleration: return new ArFreeLaunchEvaluator();
                case ArMissionKind.Cruise: return new ArHoverClimbEvaluator();
                case ArMissionKind.Landing: return new ArLandingMissionEvaluator();
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}