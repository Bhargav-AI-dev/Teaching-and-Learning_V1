using System;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Free-play state machine: Boot, Card, Flying, Hover, Alert, Evaluation, Rescue, Failed, Success, Blast, TopicComplete.</summary>
    public sealed class ArRocketGameStateMachine : MonoBehaviour
    {
        public ArMissionPhase Phase { get; private set; } = ArMissionPhase.Boot;

        public event Action<ArMissionPhase, ArMissionPhase> PhaseChanged;

        /// <summary>Whether the transition is part of the defined flow.</summary>
        public static bool IsAllowed(ArMissionPhase from, ArMissionPhase to)
        {
            if (from == to) return false;
            switch (from)
            {
                case ArMissionPhase.Boot: return to == ArMissionPhase.Card;
                case ArMissionPhase.Card: return to == ArMissionPhase.Flying;
                case ArMissionPhase.Flying: return to == ArMissionPhase.Hover || to == ArMissionPhase.Alert || to == ArMissionPhase.Evaluation || to == ArMissionPhase.Card;
                case ArMissionPhase.Hover: return to == ArMissionPhase.Flying || to == ArMissionPhase.Card;
                case ArMissionPhase.Alert: return to == ArMissionPhase.Flying || to == ArMissionPhase.Evaluation || to == ArMissionPhase.Card;
                case ArMissionPhase.Evaluation: return to == ArMissionPhase.Success || to == ArMissionPhase.Rescue || to == ArMissionPhase.Failed || to == ArMissionPhase.Blast;
                case ArMissionPhase.Rescue: return to == ArMissionPhase.Card || to == ArMissionPhase.Failed || to == ArMissionPhase.Blast;
                case ArMissionPhase.Failed: return to == ArMissionPhase.Card;
                case ArMissionPhase.Success: return to == ArMissionPhase.Card || to == ArMissionPhase.TopicComplete;
                case ArMissionPhase.Blast: return to == ArMissionPhase.Card;
                case ArMissionPhase.TopicComplete: return to == ArMissionPhase.Card;
                default: return false;
            }
        }

        /// <summary>Enters a phase when the transition is allowed. Returns false otherwise.</summary>
        public bool TryEnter(ArMissionPhase next)
        {
            if (!IsAllowed(Phase, next)) return false;
            var old = Phase;
            Phase = next;
            if (PhaseChanged != null) PhaseChanged(old, next);
            return true;
        }

        /// <summary>True while the simulation clock should be ticked (flying, hovering, alert).</summary>
        public bool IsPlaying { get { return Phase == ArMissionPhase.Flying || Phase == ArMissionPhase.Alert || Phase == ArMissionPhase.Hover; } }
    }
}