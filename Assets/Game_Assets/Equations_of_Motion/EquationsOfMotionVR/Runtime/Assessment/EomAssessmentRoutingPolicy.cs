using System;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>3 correct: topic complete. 2 correct: Level 2 again (new variants), then Level 3 and a fresh assessment. 0-1: Level 1 again.</summary>
    public static class EomAssessmentRoutingPolicy
    {
        public const int QuestionCount = 3;

        public static EomAssessmentRoute Route(int correct)
        {
            if (correct < 0 || correct > QuestionCount) throw new ArgumentOutOfRangeException("correct");
            if (correct == 3) return EomAssessmentRoute.TopicComplete;
            if (correct == 2) return EomAssessmentRoute.RestartLevel2;
            return EomAssessmentRoute.RestartLevel1;
        }

        public static string Describe(EomAssessmentRoute r)
        {
            switch (r)
            {
                case EomAssessmentRoute.TopicComplete: return "All three correct \u2014 the exit is open.";
                case EomAssessmentRoute.RestartLevel2: return "2 of 3 correct. Practise again from Level 2 with new problems, then Level 3 and a fresh check.";
                default: return "Let's rebuild the equations. Level 1 restarts with a new layout, then Levels 2, 3 and a fresh check.";
            }
        }
    }
}