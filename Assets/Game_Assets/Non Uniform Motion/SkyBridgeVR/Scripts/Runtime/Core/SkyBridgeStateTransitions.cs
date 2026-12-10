using System.Collections.Generic;
using S = TeachingAndLearning.NonUniformMotionVR.SkyBridgeGameState;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>The allowed transitions of §13. Anything else is refused by the flow (and logged).
    /// A controlled level restart (from the pause menu) is allowed from any in-level state.</summary>
    public static class SkyBridgeStateTransitions
    {
        static readonly Dictionary<S, S[]> Allowed = new Dictionary<S, S[]>
        {
            { S.Boot, new[] { S.Intro } },
            { S.Intro, new[] { S.VariantReset } },
            { S.LevelBriefing, new[] { S.OptionalLifeQuestion, S.AtCheckpoint } },
            { S.OptionalLifeQuestion, new[] { S.LevelBriefing } },
            { S.AtCheckpoint, new[] { S.RepairInput, S.ReadyToCross } },
            { S.RepairInput, new[] { S.Building, S.Collapse } },
            { S.Building, new[] { S.ReadyToCross } },
            { S.ReadyToCross, new[] { S.Traversing } },
            { S.Traversing, new[] { S.IntervalEvidence } },
            { S.IntervalEvidence, new[] { S.AtCheckpoint, S.LevelComplete } },
            { S.Collapse, new[] { S.SafeRespawn } },
            { S.SafeRespawn, new[] { S.FailureFeedback } },
            { S.FailureFeedback, new[] { S.RecoveryQuestion, S.SpendLife, S.LevelFailed } },
            { S.RecoveryQuestion, new[] { S.FailureFeedback } },
            { S.SpendLife, new[] { S.VariantReset } },
            { S.LevelFailed, new[] { S.RestartLevel } },
            { S.RestartLevel, new[] { S.VariantReset } },
            { S.VariantReset, new[] { S.LevelBriefing } },
            { S.LevelComplete, new[] { S.ReplayEvidence, S.VariantReset, S.FinalQuiz } },
            { S.ReplayEvidence, new[] { S.LevelComplete } },
            { S.FinalQuiz, new[] { S.QuizResult } },
            { S.QuizResult, new[] { S.TopicComplete, S.Remediation } },
            { S.Remediation, new[] { S.VariantReset } },
            { S.TopicComplete, new S[0] },
        };

        public static bool InLevel(S s)
        {
            switch (s)
            {
                case S.LevelBriefing: case S.OptionalLifeQuestion: case S.AtCheckpoint: case S.RepairInput: case S.Building:
                case S.ReadyToCross: case S.Traversing: case S.IntervalEvidence: case S.FailureFeedback: case S.RecoveryQuestion:
                case S.LevelFailed:
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsAllowed(S from, S to)
        {
            if (to == S.RestartLevel && InLevel(from)) return true;
            return Allowed.TryGetValue(from, out var next) && System.Array.IndexOf(next, to) >= 0;
        }
    }
}
