namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Pure transition table for the activity. The flow controller is the only caller; UI classes go through the
    /// controller's request methods and never touch this object.
    /// </summary>
    public sealed class VelocityGameStateMachine
    {
        VelocityGameState current = VelocityGameState.Boot;
        VelocityGameState resumeState = VelocityGameState.Boot;

        public VelocityGameState Current => current;
        public VelocityGameState ResumeState => resumeState;
        public bool IsPaused => current == VelocityGameState.Paused;

        public static bool CanPauseFrom(VelocityGameState s)
        {
            return s == VelocityGameState.Introduction || s == VelocityGameState.LevelBriefing
                || s == VelocityGameState.LevelReady || s == VelocityGameState.LevelRunning;
        }

        public static bool IsLegal(VelocityGameState from, VelocityGameState to)
        {
            if (to == VelocityGameState.Paused) return CanPauseFrom(from);
            switch (from)
            {
                case VelocityGameState.Boot: return to == VelocityGameState.Introduction;
                case VelocityGameState.Introduction: return to == VelocityGameState.LevelBriefing;
                case VelocityGameState.LevelBriefing: return to == VelocityGameState.LevelReady;
                case VelocityGameState.LevelReady: return to == VelocityGameState.LevelRunning;
                case VelocityGameState.LevelRunning: return to == VelocityGameState.LevelFailed || to == VelocityGameState.LevelComplete || to == VelocityGameState.LevelQuestion;
                case VelocityGameState.LevelQuestion: return to == VelocityGameState.LevelComplete || to == VelocityGameState.LevelFailed;
                case VelocityGameState.LevelFailed: return to == VelocityGameState.FailureReplay || to == VelocityGameState.VariantTransition;
                case VelocityGameState.FailureReplay: return to == VelocityGameState.LevelFailed;
                case VelocityGameState.VariantTransition: return to == VelocityGameState.LevelBriefing;
                case VelocityGameState.LevelComplete:
                    return to == VelocityGameState.SuccessReplay || to == VelocityGameState.LevelBriefing || to == VelocityGameState.FinalQuiz;
                case VelocityGameState.SuccessReplay: return to == VelocityGameState.LevelComplete;
                case VelocityGameState.FinalQuiz: return to == VelocityGameState.QuizResult;
                case VelocityGameState.QuizResult: return to == VelocityGameState.TopicComplete || to == VelocityGameState.LevelBriefing;
                default: return false;
            }
        }

        public bool TryTransition(VelocityGameState to)
        {
            if (!IsLegal(current, to)) return false;
            if (to == VelocityGameState.Paused) resumeState = current;
            current = to;
            return true;
        }

        public bool TryResume()
        {
            if (current != VelocityGameState.Paused) return false;
            current = resumeState;
            return true;
        }

        public void Reset()
        {
            current = VelocityGameState.Boot;
            resumeState = VelocityGameState.Boot;
        }
    }
}