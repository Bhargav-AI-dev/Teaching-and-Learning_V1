using System;

namespace DistanceDisplacement
{
    /// <summary>Small static event hub so UI, audio and logging can listen without hard references.</summary>
    public static class DDEventBus
    {
        public static event Action<DDGameState, DDGameState> StateChanged;
        public static event Action<DistanceMarker> MarkerReached;
        public static event Action<string, int, bool> Answered;
        public static event Action<string> Subtitle;
        public static event Action<int, int, string> Scored;

        public static void RaiseState(DDGameState from, DDGameState to) => StateChanged?.Invoke(from, to);
        public static void RaiseMarker(DistanceMarker marker) => MarkerReached?.Invoke(marker);
        public static void RaiseAnswer(string questionId, int choice, bool correct) => Answered?.Invoke(questionId, choice, correct);
        public static void RaiseSubtitle(string text) => Subtitle?.Invoke(text);
        public static void RaiseScore(int level, int points, string reason) => Scored?.Invoke(level, points, reason);

        /// <summary>Static events outlive scenes; the game manager clears them when it is destroyed.</summary>
        public static void Clear()
        {
            StateChanged = null;
            MarkerReached = null;
            Answered = null;
            Subtitle = null;
            Scored = null;
        }
    }
}
