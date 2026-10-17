using System.Collections.Generic;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>The legal transitions of <see cref="NumGameState"/>.</summary>
    public static class NumGameStateRules
    {
        static readonly Dictionary<NumGameState, NumGameState[]> Legal = new Dictionary<NumGameState, NumGameState[]>
        {
            { NumGameState.Boot, new[] { NumGameState.Introduction } },
            { NumGameState.Introduction, new[] { NumGameState.Prediction, NumGameState.Introduction } },
            { NumGameState.Prediction, new[] { NumGameState.Ride, NumGameState.Introduction } },
            { NumGameState.Ride, new[] { NumGameState.CheckpointPause, NumGameState.Introduction } },
            { NumGameState.CheckpointPause, new[] { NumGameState.Ride, NumGameState.LevelFeedback, NumGameState.LevelComplete, NumGameState.CheckpointPause } },
            { NumGameState.LevelFeedback, new[] { NumGameState.Introduction } },
            { NumGameState.LevelComplete, new[] { NumGameState.Introduction, NumGameState.FinalQuiz } },
            { NumGameState.FinalQuiz, new[] { NumGameState.Transition, NumGameState.Introduction } },
            { NumGameState.Transition, new[] { NumGameState.Introduction } }
        };

        public static bool CanTransition(NumGameState from, NumGameState to)
        {
            if (!Legal.TryGetValue(from, out var targets)) return false;
            foreach (var t in targets) if (t == to) return true;
            return false;
        }
    }
}