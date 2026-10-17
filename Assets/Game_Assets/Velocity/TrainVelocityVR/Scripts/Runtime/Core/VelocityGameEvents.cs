using System;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Payload: one legal state change.</summary>
    public readonly struct VelocityStateChange
    {
        public readonly VelocityGameState From;
        public readonly VelocityGameState To;
        public VelocityStateChange(VelocityGameState from, VelocityGameState to) { From = from; To = to; }
    }

    /// <summary>Payload: a failed attempt, with the observation-based hint (never a solution).</summary>
    public readonly struct VelocityFailureReport
    {
        public readonly int LevelIndex;
        public readonly VelocityFailureCause Cause;
        public readonly VelocityTrainId Train;
        public readonly string Message;
        public readonly string Hint;
        public readonly float CausalTime;
        public VelocityFailureReport(int levelIndex, VelocityFailureCause cause, VelocityTrainId train, string message, string hint, float causalTime)
        {
            LevelIndex = levelIndex; Cause = cause; Train = train; Message = message; Hint = hint; CausalTime = causalTime;
        }
    }

    /// <summary>Payload: a successful attempt, with the decisive moment for the success replay and a debrief.</summary>
    public readonly struct VelocitySuccessReport
    {
        public readonly int LevelIndex;
        public readonly float DecisiveTime;
        public readonly string Debrief;
        public VelocitySuccessReport(int levelIndex, float decisiveTime, string debrief)
        {
            LevelIndex = levelIndex; DecisiveTime = decisiveTime; Debrief = debrief;
        }
    }

    /// <summary>Payload: a learner action that was refused (e.g. reversal while moving).</summary>
    public readonly struct VelocityRejection
    {
        public readonly VelocityTrainId Train;
        public readonly string Message;
        public VelocityRejection(VelocityTrainId train, string message) { Train = train; Message = message; }
    }

    /// <summary>
    /// Strongly typed gameplay channel. One instance is created by the bootstrap and handed to every system through
    /// explicit initialisation; listeners subscribe in OnEnable/Initialize and unsubscribe in OnDisable.
    /// </summary>
    public sealed class VelocityGameEvents
    {
        public event Action<VelocityStateChange> StateChanged;
        public event Action<VelocityTrainId> TrainSelected;
        public event Action<VelocityRejection> ActionRejected;
        public event Action<VelocityHapticKind> HapticRequested;
        public event Action<string> MessagePosted;
        public event Action<int, VelocityLevelVariant> LevelActivated;
        public event Action<VelocityFailureReport> LevelFailed;
        public event Action<VelocitySuccessReport> LevelSucceeded;
        public event Action<int> QuizScored;

        public void RaiseStateChanged(VelocityGameState from, VelocityGameState to) { StateChanged?.Invoke(new VelocityStateChange(from, to)); }
        public void RaiseTrainSelected(VelocityTrainId id) { TrainSelected?.Invoke(id); }
        public void RaiseRejected(VelocityTrainId id, string message) { ActionRejected?.Invoke(new VelocityRejection(id, message)); }
        public void RaiseHaptic(VelocityHapticKind kind) { HapticRequested?.Invoke(kind); }
        public void PostMessage(string message) { MessagePosted?.Invoke(message); }
        public void RaiseLevelActivated(int level, VelocityLevelVariant variant) { LevelActivated?.Invoke(level, variant); }
        public void RaiseLevelFailed(VelocityFailureReport report) { LevelFailed?.Invoke(report); }
        public void RaiseLevelSucceeded(VelocitySuccessReport report) { LevelSucceeded?.Invoke(report); }
        public void RaiseQuizScored(int correct) { QuizScored?.Invoke(correct); }
    }
}