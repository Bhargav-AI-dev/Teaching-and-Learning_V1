using System;

namespace TeachingAndLearning.UniformMotionVR
{
    public enum UniformHapticKind { Socket, Marker, Hit, Warning, Complete, Press }

    public enum UniformAudioCue { Launch, Hit, Miss, Success, Failure, LevelComplete, Click }

    public readonly struct UniformStateChange
    {
        public readonly UniformMotionGameState From;
        public readonly UniformMotionGameState To;
        public UniformStateChange(UniformMotionGameState from, UniformMotionGameState to) { From = from; To = to; }
    }

    /// <summary>Strongly typed gameplay events shared by flow, views, audio and haptics.</summary>
    public sealed class UniformMotionGameEvents
    {
        public event Action<UniformStateChange> StateChanged;
        public event Action<UniformMotionAttemptResult> AttemptResolved;
        public event Action<UniformMotionLevelId> LevelCompleted;
        public event Action<UniformHapticKind> HapticRequested;
        public event Action<UniformAudioCue> AudioRequested;
        public event Action<int> QuizSubmitted;

        public void RaiseStateChanged(UniformMotionGameState from, UniformMotionGameState to) { StateChanged?.Invoke(new UniformStateChange(from, to)); }
        public void RaiseAttemptResolved(UniformMotionAttemptResult result) { AttemptResolved?.Invoke(result); }
        public void RaiseLevelCompleted(UniformMotionLevelId level) { LevelCompleted?.Invoke(level); }
        public void RaiseHaptic(UniformHapticKind kind) { HapticRequested?.Invoke(kind); }
        public void RaiseAudio(UniformAudioCue cue) { AudioRequested?.Invoke(cue); }
        public void RaiseQuizSubmitted(int score) { QuizSubmitted?.Invoke(score); }
    }
}