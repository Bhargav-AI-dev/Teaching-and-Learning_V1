using System;

namespace TeachingAndLearning.UniformMotionVR
{
    public enum UniformAssessmentRoute { TopicComplete, ReviewFromLevel2, ReviewFromLevel1 }

    /// <summary>Exact score routing after the three concept questions.</summary>
    public static class UniformMotionAssessmentRouter
    {
        public const int QuestionCount = 3;

        public static UniformAssessmentRoute Route(int correct)
        {
            if (correct < 0 || correct > QuestionCount) throw new ArgumentOutOfRangeException(nameof(correct), "Score must be between 0 and 3.");
            if (correct == 3) return UniformAssessmentRoute.TopicComplete;
            if (correct == 2) return UniformAssessmentRoute.ReviewFromLevel2;
            return UniformAssessmentRoute.ReviewFromLevel1;
        }

        /// <summary>Applies the route to progress: 2 keeps Level 1 and resets 2 and 3; 0 or 1 resets everything.</summary>
        public static UniformMotionLevelId Apply(UniformAssessmentRoute route, UniformMotionSessionProgress progress)
        {
            progress.ClearQuiz();
            switch (route)
            {
                case UniformAssessmentRoute.ReviewFromLevel2:
                    progress.ResetLevel(UniformMotionLevelId.Level2ConstantVelocity);
                    progress.ResetLevel(UniformMotionLevelId.Level3FutureInterception);
                    return UniformMotionLevelId.Level2ConstantVelocity;
                case UniformAssessmentRoute.ReviewFromLevel1:
                    progress.ResetLevel(UniformMotionLevelId.Level1StationaryTargets);
                    progress.ResetLevel(UniformMotionLevelId.Level2ConstantVelocity);
                    progress.ResetLevel(UniformMotionLevelId.Level3FutureInterception);
                    return UniformMotionLevelId.Level1StationaryTargets;
                default:
                    return UniformMotionLevelId.Level3FutureInterception;
            }
        }
    }
}