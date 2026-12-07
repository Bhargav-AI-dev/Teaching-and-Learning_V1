using System;
using System.Collections.Generic;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Result of evaluating one controller contact with a window.</summary>
    public enum NSStrikeOutcome
    {
        Accepted,
        NotGameplay,
        Untracked,
        NoContact,
        TooFar,
        NotRearmed,
        NoIntent,
        /// <summary>Deliberate contact but slower than the punch threshold: crack ripple + "PUNCH it harder!".</summary>
        TooSoft,
        AlreadyBroken,
        WrongTarget,
        NotAtAnchor,
        Duplicate
    }

    /// <summary>What the level rules say about a window at the moment of contact.</summary>
    public enum NSTargetRule
    {
        RequiredNext,
        NotAtAnchor,
        WrongTarget
    }

    [Serializable]
    public sealed class NSStrikeSettings
    {
        public const float NormalPunchSpeed = 1.2f;
        public const float EasyPunchSpeed = 0.6f;

        [Tooltip("Logical centreline position must be within this many metres (loop-aware) of the window's station.")]
        public float approachTolerance = 0.3f;
        [Tooltip("Horizontal distance from the head to the window centre must be within this many metres.")]
        public float nearRange = 1.2f;
        [Tooltip("PUNCH: fist speed into the glass face (along its normal, relative to the rig, peak of the last 3 frames) needed to break it (m/s).")]
        public float minPunchSpeed = NormalPunchSpeed;
        [Tooltip("Slower deliberate contact than this is ignored (e.g. locomotion carrying a still hand); between this and the punch speed the glass only cracks.")]
        public float softTouchSpeed = 0.08f;
    }

    /// <summary>Explicit evidence gathered by the strike sensor and game state for one contact.</summary>
    public struct NSStrikeEvidence
    {
        public int StationId;
        public bool GameplayActive;
        public bool ControllerTracked;
        public bool Contact;
        public bool Rearmed;
        public double PlayerU;
        public float HeadToGlassHorizontal;
        /// <summary>Fist speed into the glass (m/s, rig-relative, along the glass normal).</summary>
        public float ApproachSpeed;
        public bool GlassBroken;
        public NSTargetRule Rule;
        public int Frame;
    }

    /// <summary>
    /// The mandatory proximity and real-strike gate (plan section 5.3). All four conditions must hold; an accepted strike is
    /// locked before any effect is spawned so duplicates (two controllers, held overlap) can never count twice.
    /// </summary>
    public sealed class NSStrikeValidator
    {
        readonly HashSet<int> accepted = new HashSet<int>();
        int lockedFrame = int.MinValue;

        public NSStrikeSettings Settings { get; private set; }

        public NSStrikeValidator(NSStrikeSettings settings)
        {
            Settings = settings ?? new NSStrikeSettings();
        }

        public bool IsAccepted(int stationId) { return accepted.Contains(stationId); }

        /// <summary>Clears accepted windows for a fresh round (windows are rebuilt at the same time).</summary>
        public void ResetRound()
        {
            accepted.Clear();
            lockedFrame = int.MinValue;
        }

        /// <summary>Evaluates without side effects.</summary>
        public NSStrikeOutcome Evaluate(NSStrikeEvidence e)
        {
            // 1. gameplay state
            if (!e.GameplayActive) return NSStrikeOutcome.NotGameplay;
            // 3. tracked controller actually in contact
            if (!e.ControllerTracked) return NSStrikeOutcome.Untracked;
            if (!e.Contact) return NSStrikeOutcome.NoContact;
            // 2. proximity: logical station position and head distance
            if (!NSTrackGeometry.IsValidStation(e.StationId)) return NSStrikeOutcome.WrongTarget;
            if (NSTrackGeometry.DistanceToStation(e.PlayerU, e.StationId) > Settings.approachTolerance + 1e-6) return NSStrikeOutcome.TooFar;
            if (e.HeadToGlassHorizontal > Settings.nearRange) return NSStrikeOutcome.TooFar;
            // 4. rearmed, fresh intentional reach
            if (!e.Rearmed) return NSStrikeOutcome.NotRearmed;
            if (e.ApproachSpeed < Settings.softTouchSpeed) return NSStrikeOutcome.NoIntent;
            if (e.GlassBroken || accepted.Contains(e.StationId)) return NSStrikeOutcome.AlreadyBroken;
            if (e.Rule == NSTargetRule.WrongTarget) return NSStrikeOutcome.WrongTarget;
            if (e.Rule == NSTargetRule.NotAtAnchor) return NSStrikeOutcome.NotAtAnchor;
            if (e.ApproachSpeed < Settings.minPunchSpeed) return NSStrikeOutcome.TooSoft;
            if (lockedFrame == e.Frame) return NSStrikeOutcome.Duplicate;
            return NSStrikeOutcome.Accepted;
        }

        /// <summary>Evaluates and, when accepted, locks the window and the frame before returning.</summary>
        public NSStrikeOutcome TryAccept(NSStrikeEvidence e)
        {
            var outcome = Evaluate(e);
            if (outcome == NSStrikeOutcome.Accepted)
            {
                accepted.Add(e.StationId);
                lockedFrame = e.Frame;
            }
            return outcome;
        }
    }
}
