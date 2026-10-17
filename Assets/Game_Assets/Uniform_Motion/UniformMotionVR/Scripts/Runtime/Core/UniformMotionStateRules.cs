using System.Collections.Generic;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>The legal state transitions. Only UniformMotionGameFlowController applies them.</summary>
    public static class UniformMotionStateRules
    {
        static readonly Dictionary<UniformMotionGameState, UniformMotionGameState[]> Legal = new Dictionary<UniformMotionGameState, UniformMotionGameState[]>
        {
            { UniformMotionGameState.Boot, new[] { UniformMotionGameState.Introduction } },
            { UniformMotionGameState.Introduction, new[] { UniformMotionGameState.LevelBriefing } },
            { UniformMotionGameState.LevelBriefing, new[] { UniformMotionGameState.Demonstration, UniformMotionGameState.Prediction } },
            { UniformMotionGameState.Demonstration, new[] { UniformMotionGameState.Prediction, UniformMotionGameState.ReadyToLaunch } },
            { UniformMotionGameState.Prediction, new[] { UniformMotionGameState.ReadyToLaunch } },
            { UniformMotionGameState.ReadyToLaunch, new[] { UniformMotionGameState.AttemptRunning, UniformMotionGameState.Prediction } },
            { UniformMotionGameState.AttemptRunning, new[] { UniformMotionGameState.AttemptEvaluating } },
            // The next trial of the same level starts with its own observation/prediction step.
            { UniformMotionGameState.AttemptEvaluating, new[] { UniformMotionGameState.ReadyToLaunch, UniformMotionGameState.Prediction, UniformMotionGameState.Demonstration, UniformMotionGameState.Feedback, UniformMotionGameState.LevelComplete } },
            { UniformMotionGameState.Feedback, new[] { UniformMotionGameState.VariantTransition } },
            { UniformMotionGameState.VariantTransition, new[] { UniformMotionGameState.LevelBriefing } },
            { UniformMotionGameState.LevelComplete, new[] { UniformMotionGameState.SuccessReplay, UniformMotionGameState.LevelBriefing, UniformMotionGameState.FinalQuiz } },
            { UniformMotionGameState.SuccessReplay, new[] { UniformMotionGameState.LevelComplete } },
            { UniformMotionGameState.FinalQuiz, new[] { UniformMotionGameState.QuizResult } },
            { UniformMotionGameState.QuizResult, new[] { UniformMotionGameState.TopicComplete, UniformMotionGameState.LevelBriefing } },
            { UniformMotionGameState.TopicComplete, new UniformMotionGameState[0] },
            { UniformMotionGameState.Paused, new UniformMotionGameState[0] }
        };

        /// <summary>Pause may be entered from any state except Boot/Paused and only returns to the state it paused.</summary>
        public static bool IsLegal(UniformMotionGameState from, UniformMotionGameState to)
        {
            if (to == UniformMotionGameState.Paused) return from != UniformMotionGameState.Paused && from != UniformMotionGameState.Boot;
            if (!Legal.TryGetValue(from, out var targets)) return false;
            for (int i = 0; i < targets.Length; i++) if (targets[i] == to) return true;
            return false;
        }
    }
}