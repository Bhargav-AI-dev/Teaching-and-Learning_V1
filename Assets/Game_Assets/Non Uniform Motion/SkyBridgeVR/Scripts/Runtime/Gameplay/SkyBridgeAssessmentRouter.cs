using System;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Pure routing of the final score (§11): 3 → topic complete, 2 → from Level 2, 0–1 → from Level 1.</summary>
    public static class SkyBridgeAssessmentRouter
    {
        public static SkyBridgeRoute Route(int score)
        {
            if (score < 0 || score > SkyBridgeFinalQuizController.QuestionCount) throw new ArgumentOutOfRangeException(nameof(score));
            if (score == 3) return SkyBridgeRoute.TopicComplete;
            if (score == 2) return SkyBridgeRoute.RepeatFromLevel2;
            return SkyBridgeRoute.RepeatFromLevel1;
        }

        /// <summary>The 0-based level the route starts again from (-1 for topic complete).</summary>
        public static int RestartLevelIndex(SkyBridgeRoute route)
        {
            switch (route)
            {
                case SkyBridgeRoute.RepeatFromLevel2: return 1;
                case SkyBridgeRoute.RepeatFromLevel1: return 0;
                default: return -1;
            }
        }
    }
}
