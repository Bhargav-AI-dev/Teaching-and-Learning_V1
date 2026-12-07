using System;
using System.Collections.Generic;

namespace DistanceDisplacement.NumberSmash
{
    public enum NSGameState
    {
        /// <summary>Waiting for the student to be chosen.</summary>
        Intro,
        /// <summary>A pop-up (level intro or the next task) is waiting for OK.</summary>
        Instructions,
        /// <summary>Walking and punching: the only state that accepts locomotion and strikes.</summary>
        TravelAndSmash,
        /// <summary>A multiple-choice question is open on the kiosk.</summary>
        Answer,
        /// <summary>The reveal pop-up after the measurement question(s).</summary>
        Result,
        /// <summary>The level-complete pop-up.</summary>
        NextLevel,
        /// <summary>The final summary after Level 3.</summary>
        Completed,
        Paused
    }

    /// <summary>
    /// Deterministic lesson state machine. Per level: Instructions (intro) -> TravelAndSmash -> Answer -> Result
    /// [-> Instructions -> TravelAndSmash -> Answer -> Result] -> Answer (concept) -> NextLevel; after Level 3, Completed.
    /// Paused is an overlay that restores the exact prior state. Only TravelAndSmash accepts locomotion and strikes.
    /// </summary>
    public sealed class NSStateMachine
    {
        static readonly Dictionary<NSGameState, NSGameState[]> Allowed = new Dictionary<NSGameState, NSGameState[]>
        {
            { NSGameState.Intro, new[] { NSGameState.Instructions } },
            { NSGameState.Instructions, new[] { NSGameState.TravelAndSmash, NSGameState.Intro } },
            { NSGameState.TravelAndSmash, new[] { NSGameState.Answer, NSGameState.Instructions, NSGameState.Intro } },
            { NSGameState.Answer, new[] { NSGameState.Result, NSGameState.NextLevel, NSGameState.Instructions, NSGameState.Intro } },
            { NSGameState.Result, new[] { NSGameState.Answer, NSGameState.Instructions, NSGameState.Intro } },
            { NSGameState.NextLevel, new[] { NSGameState.Instructions, NSGameState.Completed, NSGameState.Intro } },
            { NSGameState.Completed, new[] { NSGameState.Instructions, NSGameState.Intro } },
            { NSGameState.Paused, new NSGameState[0] }
        };

        public NSGameState Current { get; private set; }
        /// <summary>State restored by Resume.</summary>
        public NSGameState ResumeState { get; private set; }
        public bool IsPaused { get { return Current == NSGameState.Paused; } }
        public bool AcceptsGameplayInput { get { return Current == NSGameState.TravelAndSmash; } }

        /// <summary>(from, to)</summary>
        public event Action<NSGameState, NSGameState> Changed;

        public NSStateMachine(NSGameState initial = NSGameState.Intro)
        {
            Current = initial;
            ResumeState = initial;
        }

        /// <summary>Whether the (underlying, when paused) state may move to 'to'.</summary>
        public bool CanTransition(NSGameState to)
        {
            if (to == NSGameState.Paused) return false;
            var from = IsPaused ? ResumeState : Current;
            if (to == from) return true;
            NSGameState[] list;
            return Allowed.TryGetValue(from, out list) && Array.IndexOf(list, to) >= 0;
        }

        /// <summary>
        /// Moves to 'to' if allowed. While paused, the overlay stays and only the state restored by Resume changes
        /// (so automatic flow steps never silently un-pause the lesson).
        /// </summary>
        public bool TryTransition(NSGameState to)
        {
            if (!CanTransition(to)) return false;
            if (IsPaused) { ResumeState = to; return true; }
            if (to == Current) return true;
            var from = Current;
            Current = to;
            if (Changed != null) Changed(from, to);
            return true;
        }

        public bool Pause()
        {
            if (IsPaused) return false;
            ResumeState = Current;
            var from = Current;
            Current = NSGameState.Paused;
            if (Changed != null) Changed(from, Current);
            return true;
        }

        public bool Resume()
        {
            if (!IsPaused) return false;
            Current = ResumeState;
            if (Changed != null) Changed(NSGameState.Paused, Current);
            return true;
        }
    }
}
