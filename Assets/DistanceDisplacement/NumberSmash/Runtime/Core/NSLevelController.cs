using System;
using System.Collections.Generic;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Owns the current walk's ordered targets. It decides the guided movement constraint (stop anchors), whether a window is
    /// the required next target, and advances on accepted hits. Pure C#: no scene access.
    /// </summary>
    public sealed class NSLevelController
    {
        /// <summary>Station/route tolerance used for anchors (plan: +/-0.05 m).</summary>
        public const double AnchorTolerance = 0.05;

        readonly List<int> pendingScratch = new List<int>();
        double lastAnchorU;

        public NSTrialDefinition Trial { get; private set; }
        public int StepIndex { get; private set; }
        public bool IsComplete { get { return Trial != null && StepIndex >= Trial.Steps.Length; } }
        public bool HasTrial { get { return Trial != null; } }

        /// <summary>Raised with the index of the completed step.</summary>
        public event Action<int> StepCompleted;
        public event Action TrialCompleted;

        public void Begin(NSTrialDefinition trial)
        {
            Trial = trial;
            StepIndex = 0;
            lastAnchorU = trial != null ? trial.StartU : 0.0;
        }

        public void Clear()
        {
            Trial = null;
            StepIndex = 0;
            lastAnchorU = 0.0;
        }

        public bool TryGetCurrentStep(out NSTargetStep step)
        {
            if (Trial == null || IsComplete) { step = default(NSTargetStep); return false; }
            step = Trial.Steps[StepIndex];
            return true;
        }

        /// <summary>The station whose window is the next required smash, or -1.</summary>
        public int NextSmashStation
        {
            get { NSTargetStep s; return TryGetCurrentStep(out s) ? s.StationId : -1; }
        }

        /// <summary>True when station 0's home window is the active target.</summary>
        public bool HomeWindowActive
        {
            get { NSTargetStep s; return TryGetCurrentStep(out s) && s.Kind == NSStepKind.HomeSmash; }
        }

        public double LastAnchorU { get { return lastAnchorU; } }

        public bool AtCurrentAnchor(double u)
        {
            NSTargetStep s;
            return TryGetCurrentStep(out s) && Math.Abs(u - s.AnchorU) <= AnchorTolerance;
        }

        /// <summary>Guided movement allowed right now. Locked while waiting at an anchor for the strike, and after completion.</summary>
        public NSMoveConstraint CurrentConstraint(double u)
        {
            NSTargetStep s;
            if (!TryGetCurrentStep(out s)) return NSMoveConstraint.Locked;
            if (Math.Abs(u - s.AnchorU) <= 1e-9) return NSMoveConstraint.Locked;
            return NSMoveConstraint.Toward(lastAnchorU, s.AnchorU);
        }

        /// <summary>Level rule for a strike on the given window with the player at u.</summary>
        public NSTargetRule RuleFor(int stationId, double u)
        {
            NSTargetStep s;
            if (!TryGetCurrentStep(out s)) return NSTargetRule.WrongTarget;
            if (s.StationId != stationId) return NSTargetRule.WrongTarget;
            if (Math.Abs(u - s.AnchorU) > AnchorTolerance) return NSTargetRule.NotAtAnchor;
            return NSTargetRule.RequiredNext;
        }

        /// <summary>Advances after an accepted smash of the required window. Returns false if it was not the required one.</summary>
        public bool RegisterHit(int stationId)
        {
            NSTargetStep s;
            if (!TryGetCurrentStep(out s) || s.StationId != stationId) return false;
            lastAnchorU = s.AnchorU;
            int done = StepIndex;
            StepIndex++;
            if (StepCompleted != null) StepCompleted(done);
            if (IsComplete && TrialCompleted != null) TrialCompleted();
            return true;
        }

        /// <summary>Stations still to be smashed (green set), in order. The list is reused; copy it if kept.</summary>
        public List<int> PendingSmashStations()
        {
            pendingScratch.Clear();
            if (Trial == null) return pendingScratch;
            for (int i = StepIndex; i < Trial.Steps.Length; i++)
                if (!pendingScratch.Contains(Trial.Steps[i].StationId)) pendingScratch.Add(Trial.Steps[i].StationId);
            return pendingScratch;
        }

        /// <summary>The HUD task line: "Go to window 15 and PUNCH it", or "" when there is nothing to punch.</summary>
        public string TaskLine()
        {
            NSTargetStep s;
            if (!TryGetCurrentStep(out s)) return "";
            int label = NSTrackGeometry.Label(s.StationId);
            return s.Kind == NSStepKind.HomeSmash ? "Go round to START (window 0) and PUNCH it" : "Go to window " + label + " and PUNCH it";
        }
    }
}
