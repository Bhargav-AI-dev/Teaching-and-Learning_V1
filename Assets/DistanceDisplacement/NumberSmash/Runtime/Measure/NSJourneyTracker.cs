using System;
using System.Collections.Generic;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Immutable measurement result in world metres (X, Z). Compass: +X is West, +Z is South (NSDirectionUtil).</summary>
    public readonly struct NSJourneySnapshot
    {
        public readonly double U;
        public readonly double OriginU;
        public readonly double Distance;
        public readonly double X;
        public readonly double Z;
        public readonly double OriginX;
        public readonly double OriginZ;

        public NSJourneySnapshot(double u, double originU, double distance)
        {
            U = u;
            OriginU = originU;
            Distance = distance;
            NSTrackGeometry.PointXZ(u, out X, out Z);
            NSTrackGeometry.PointXZ(originU, out OriginX, out OriginZ);
        }

        public double DisplacementX { get { return X - OriginX; } }
        public double DisplacementZ { get { return Z - OriginZ; } }
        public double DisplacementMagnitude { get { return NSDirectionUtil.Magnitude(DisplacementX, DisplacementZ); } }
        public NSDirection AxisDirection { get { return NSDirectionUtil.AxisDirection(DisplacementX, DisplacementZ); } }
        public int CurrentStation { get { return NSTrackGeometry.StationAt(U); } }
        public Vector3 Position(float y) { return new Vector3((float)X, y, (float)Z); }
        public Vector3 Origin(float y) { return new Vector3((float)OriginX, y, (float)OriginZ); }
        public string DisplacementText { get { return NSDirectionUtil.Describe(DisplacementX, DisplacementZ); } }
    }

    /// <summary>One continuous run of travel in a single direction (unwrapped coordinates).</summary>
    public sealed class NSTrailLeg
    {
        public readonly int Direction;
        public readonly double StartU;
        public double EndU { get; internal set; }
        /// <summary>How many earlier legs already cover this leg's start: used to draw repeated traversals side by side.</summary>
        public readonly int Overlap;

        public NSTrailLeg(int direction, double startU, int overlap)
        {
            Direction = direction;
            StartU = startU;
            EndU = startU;
            Overlap = overlap;
        }

        public double Length { get { return Math.Abs(EndU - StartU); } }

        public bool Covers(double u)
        {
            double lo = Math.Min(StartU, EndU), hi = Math.Max(StartU, EndU);
            if (hi - lo >= NSTrackGeometry.Perimeter) return true;
            double w = NSTrackGeometry.Wrap(u);
            double a = NSTrackGeometry.Wrap(lo);
            double len = hi - lo;
            double rel = w - a;
            if (rel < 0) rel += NSTrackGeometry.Perimeter;
            return rel > 1e-6 && rel < len - 1e-6;
        }
    }

    /// <summary>
    /// The measured journey along the guided route. u is the unwrapped perimeter coordinate; distance is the sum of the absolute
    /// accepted changes of u; displacement is current position minus the round's origin. Only Move changes the measures and only
    /// Reset changes the origin. Head bob, hand swings, snap turns and UI never call Move.
    /// </summary>
    public sealed class NSJourneyTracker
    {
        readonly List<NSTrailLeg> legs = new List<NSTrailLeg>();

        public double U { get; private set; }
        public double OriginU { get; private set; }
        public double Distance { get; private set; }
        /// <summary>Increments every time the measurements change (views redraw on change only).</summary>
        public int Version { get; private set; }
        public IReadOnlyList<NSTrailLeg> Legs { get { return legs; } }

        public NSJourneyTracker() { Reset(0.0); }

        public NSJourneySnapshot Snapshot { get { return new NSJourneySnapshot(U, OriginU, Distance); } }

        /// <summary>New origin, zero distance, empty trail. Moving the rig here is not travel.</summary>
        public void Reset(double originU)
        {
            if (double.IsNaN(originU) || double.IsInfinity(originU)) originU = 0.0;
            U = originU;
            OriginU = originU;
            Distance = 0.0;
            legs.Clear();
            Version++;
        }

        /// <summary>Applies an accepted movement along the track. Returns the new snapshot.</summary>
        public NSJourneySnapshot Move(double delta)
        {
            if (double.IsNaN(delta) || double.IsInfinity(delta) || Math.Abs(delta) < 1e-12) return Snapshot;
            int dir = delta > 0 ? 1 : -1;
            NSTrailLeg leg = legs.Count > 0 ? legs[legs.Count - 1] : null;
            if (leg == null || leg.Direction != dir || Math.Abs(leg.EndU - U) > 1e-9)
            {
                int overlap = 0;
                double probe = U + dir * 0.01;
                for (int i = 0; i < legs.Count; i++) if (legs[i].Covers(probe)) overlap++;
                leg = new NSTrailLeg(dir, U, overlap);
                legs.Add(leg);
            }
            U += delta;
            leg.EndU = U;
            Distance += Math.Abs(delta);
            Version++;
            return Snapshot;
        }

        /// <summary>Moves to an exact unwrapped coordinate (test and scripted-route helper; still measured).</summary>
        public NSJourneySnapshot MoveTo(double targetU)
        {
            return Move(targetU - U);
        }
    }
}
