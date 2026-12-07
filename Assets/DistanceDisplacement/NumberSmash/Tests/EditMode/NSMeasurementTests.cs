using NUnit.Framework;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash.Tests
{
    /// <summary>
    /// M01-M08: geometry and the measured journey model (plan section 15), for the 10 m x 10 m square
    /// (StationSpacing = 2 m, 20 stations, 40 m perimeter). u is measured in metres.
    /// </summary>
    public class NSMeasurementTests
    {
        const double Eps = 1e-9;

        static void AssertXZ(double u, double x, double z)
        {
            NSTrackGeometry.PointXZ(u, out double px, out double pz);
            Assert.AreEqual(x, px, Eps, "x at u=" + u);
            Assert.AreEqual(z, pz, Eps, "z at u=" + u);
        }

        [Test]
        public void Geometry_DerivesFromStationSpacing()
        {
            Assert.AreEqual(5.0, NSTrackGeometry.StationSpacing, Eps);
            Assert.AreEqual(20.0, NSTrackGeometry.SideLength, Eps);
            Assert.AreEqual(80.0, NSTrackGeometry.Perimeter, Eps);
            Assert.AreEqual(16, NSTrackGeometry.StationCount);
            Assert.AreEqual(35, NSTrackGeometry.Label(7), "window labels are metres from START");
            Assert.AreEqual(12, NSTrackGeometry.StationForLabel(60));
            Assert.AreEqual(-1, NSTrackGeometry.StationForLabel(62));
        }

        [Test]
        public void M01_TrackCoordinates()
        {
            // stations 0, 5, 10, 15, 19 and "20" (= 0 again)
            AssertXZ(NSTrackGeometry.StationU(0), 0, 0);
            AssertXZ(NSTrackGeometry.StationU(4), 20, 0);     // window 20
            AssertXZ(NSTrackGeometry.StationU(8), 20, 20);    // window 40
            AssertXZ(NSTrackGeometry.StationU(12), 0, 20);    // window 60
            AssertXZ(NSTrackGeometry.StationU(15), 0, 5);     // window 75
            AssertXZ(80, 0, 0);
        }

        [Test]
        public void M01b_AllStationsUniqueAndFiveMetresApart()
        {
            for (int i = 0; i < NSTrackGeometry.StationCount; i++)
            {
                var a = NSTrackGeometry.StationPosition(i);
                var b = NSTrackGeometry.StationPosition((i + 1) % NSTrackGeometry.StationCount);
                Assert.AreEqual(5f, Vector3.Distance(a, b), 1e-5f, "station " + i + " to next");
                for (int j = i + 1; j < NSTrackGeometry.StationCount; j++)
                    Assert.Greater(Vector3.Distance(a, NSTrackGeometry.StationPosition(j)), 4f, "stations " + i + " and " + j + " distinct");
            }
            Assert.AreEqual(0.0, NSTrackGeometry.Wrap(80), Eps, "no window 80: 80 m wraps to window 0");
            Assert.AreEqual(15, NSTrackGeometry.StationAt(76.1));
            Assert.AreEqual(0, NSTrackGeometry.StationAt(79.0));
        }

        [Test]
        public void M01c_GlassOffsetOutwardAndCornerBisector()
        {
            var g7 = NSTrackGeometry.GlassPosition(7, 1.2f);   // window 35 on the east side
            Assert.AreEqual(20f + NSTrackGeometry.GlassOutwardOffset, g7.x, 1e-5f);
            Assert.AreEqual(15f, g7.z, 1e-5f);
            Assert.Less(NSTrackGeometry.GlassOutwardOffset, NSTrackGeometry.LaneHalfWidth, "windows stand over the walkway, never past its edge");
            var o0 = NSTrackGeometry.StationOutward(0);
            Assert.AreEqual(-Mathf.Sqrt(0.5f), o0.x, 1e-5f);
            Assert.AreEqual(-Mathf.Sqrt(0.5f), o0.z, 1e-5f);
            var o10 = NSTrackGeometry.StationOutward(8);    // window 40, the far corner
            Assert.Greater(o10.x, 0f);
            Assert.Greater(o10.z, 0f);
            Assert.AreEqual(0, NSTrackGeometry.StationSide(3));
            Assert.AreEqual(1, NSTrackGeometry.StationSide(4));
            Assert.AreEqual(3, NSTrackGeometry.StationSide(15));
        }

        [Test]
        public void M02_ForwardFiveThenBackTwo()
        {
            var t = new NSJourneyTracker();
            t.Reset(0);
            t.Move(5);
            var s = t.Move(-2);
            Assert.AreEqual(7.0, s.Distance, Eps);
            Assert.AreEqual(3.0, s.DisplacementX, Eps);
            Assert.AreEqual(0.0, s.DisplacementZ, Eps);
            Assert.AreEqual(NSDirection.West, s.AxisDirection, "the first side (START -> 20) runs West");
            Assert.AreEqual("3 m West", s.DisplacementText);
            Assert.AreEqual(2, t.Legs.Count, "the reversal starts a new leg");
            Assert.AreEqual(1, t.Legs[1].Overlap, "the return leg retraces the first leg");
        }

        [Test]
        public void M03_WrapWithoutJump()
        {
            var t = new NSJourneyTracker();
            t.Reset(NSTrackGeometry.StationU(15));
            var s = t.Move(5);
            Assert.AreEqual(5.0, s.Distance, Eps, "window 75 -> window 0 is 5 m");
            Assert.AreEqual(0.0, s.X, Eps);
            Assert.AreEqual(0.0, s.Z, Eps);

            t.Reset(0);
            s = t.Move(-5);
            Assert.AreEqual(5.0, s.Distance, Eps, "window 0 -> window 75 backwards is 5 m");
            Assert.AreEqual(0.0, s.X, Eps);
            Assert.AreEqual(5.0, s.Z, Eps);
            Assert.AreEqual(15, s.CurrentStation);
        }

        [Test]
        public void M04_AroundOneCorner()
        {
            var t = new NSJourneyTracker();
            t.Reset(0);
            t.MoveTo(20);
            var s = t.MoveTo(40);
            Assert.AreEqual(40.0, s.Distance, Eps);
            Assert.AreEqual(System.Math.Sqrt(800.0), s.DisplacementMagnitude, 1e-9);
            Assert.IsTrue(NSDirectionUtil.IsDiagonal(s.DisplacementX, s.DisplacementZ), "a diagonal");
            Assert.AreEqual(NSDirection.None, s.AxisDirection, "a diagonal has no single axis direction");
            Assert.AreEqual("South-West", NSDirectionUtil.CompassWord(s.DisplacementX, s.DisplacementZ), "window 40 is South-West of START");
            Assert.AreEqual("28.3 m South-West", s.DisplacementText);
        }

        [Test]
        public void M05_ReturnFromTenToFive()
        {
            var t = new NSJourneyTracker();
            t.Reset(0);
            t.MoveTo(20);
            t.MoveTo(40);
            var s = t.MoveTo(20);
            Assert.AreEqual(60.0, s.Distance, Eps);
            Assert.AreEqual(20.0, s.DisplacementX, Eps);
            Assert.AreEqual(0.0, s.DisplacementZ, Eps);
        }

        [Test]
        public void M06_FullLap()
        {
            var t = new NSJourneyTracker();
            t.Reset(0);
            for (int i = 0; i < 8000; i++) t.Move(0.01);
            var s = t.Snapshot;
            Assert.AreEqual(80.0, s.Distance, 1e-6);
            Assert.AreEqual(0.0, s.DisplacementMagnitude, 1e-6);
            Assert.AreEqual(NSDirection.None, s.AxisDirection);
            Assert.AreEqual("0 m", s.DisplacementText);
        }

        [Test]
        public void M07_NoMeasuredChangeWithoutAcceptedLocomotion()
        {
            var t = new NSJourneyTracker();
            t.Reset(6);
            int v = t.Version;
            t.Move(0);
            t.Move(double.NaN);
            t.Move(double.PositiveInfinity);
            Assert.AreEqual(0.0, t.Distance, Eps);
            Assert.AreEqual(v, t.Version);

            var c = new NSMoveConstraint(0, 20, 1);
            Assert.AreEqual(0.0, NSLocomotionMath.ComputeDelta(6, 1f, 0.02f, 2f, c, false, true), Eps, "paused/modal: no movement");
            Assert.AreEqual(0.0, NSLocomotionMath.ComputeDelta(6, 0.1f, 0.02f, 2f, c, true, true), Eps, "dead zone: no movement");
            Assert.AreEqual(0.0, NSLocomotionMath.ComputeDelta(6, 1f, 0.02f, 2f, NSMoveConstraint.Locked, true, true), Eps, "locked at anchor");
        }

        [Test]
        public void M08_ResetStartsFreshWithoutTeleportDistance()
        {
            var t = new NSJourneyTracker();
            t.Reset(0);
            t.MoveTo(14);
            t.Reset(24);
            var s = t.Snapshot;
            Assert.AreEqual(0.0, s.Distance, Eps);
            Assert.AreEqual(24.0, s.OriginU, Eps);
            Assert.AreEqual(0.0, s.DisplacementMagnitude, Eps);
            Assert.AreEqual(0, t.Legs.Count);
        }

        [Test]
        public void Locomotion_StopsExactlyAtAnchorAndBlocksReverse()
        {
            var c = NSMoveConstraint.Toward(0, 4);
            double u = 0;
            for (int i = 0; i < 1000; i++) u += NSLocomotionMath.ComputeDelta(u, 1f, 1f / 72f, 3f, c, true, true);
            Assert.AreEqual(4.0, u, Eps, "never overshoots the stop anchor");
            Assert.AreEqual(0.0, NSLocomotionMath.ComputeDelta(1.0, -1f, 0.1f, 2f, c, true, true), Eps, "pulling back is blocked on a one-way step");

            var back = NSMoveConstraint.Toward(20, 10);
            double d = NSLocomotionMath.ComputeDelta(20, 1f, 0.1f, 2f, back, true, true);
            Assert.Less(d, 0.0, "with followGuide, stick forward moves along a decreasing step");
            Assert.AreEqual(0.0, NSLocomotionMath.ComputeDelta(20, 1f, 0.1f, 2f, back, true, false), Eps, "perimeter mapping: forward (increasing) is blocked");
        }

        [Test]
        public void FreeRoaming_StopsAtEveryWindow()
        {
            var c = NSMoveConstraint.Free;
            Assert.IsTrue(c.StopAtStations);
            Assert.AreEqual(5.0, NSLocomotionMath.NextStation(0, 1), Eps);
            Assert.AreEqual(-5.0, NSLocomotionMath.NextStation(0, -1), Eps);
            Assert.AreEqual(15.0, NSLocomotionMath.NextStation(12.5, 1), Eps);
            double u = 0;
            for (int i = 0; i < 2000 && (i == 0 || !NSLocomotionMath.AtStation(u)); i++) u += NSLocomotionMath.ComputeDelta(u, 1f, 1f / 72f, 3f, c, true, true);
            Assert.AreEqual(5.0, u, Eps, "a push never runs past the next window");
            Assert.IsTrue(NSLocomotionMath.AtStation(u));
            Assert.Less(NSLocomotionMath.ComputeDelta(u, -1f, 0.1f, 2f, c, true, true), 0.0, "free routes may go back");
        }

        [Test]
        public void Corners_SplitPathPointsStayOnTheSquare()
        {
            var pts = new System.Collections.Generic.List<Vector3>();
            var scratch = new System.Collections.Generic.List<double>();
            NSTrackGeometry.PathPoints(12, 48, 0f, pts, scratch);
            Assert.AreEqual(4, pts.Count, "start, corner 20 m, corner 40 m, end");
            Assert.AreEqual(new Vector3(20, 0, 0), pts[1]);
            Assert.AreEqual(new Vector3(20, 0, 20), pts[2]);
            NSTrackGeometry.PathPoints(0, -60, 0f, pts, scratch);
            Assert.AreEqual(4, pts.Count, "0 -> window 60 (u=-20) -> window 40 (u=-40) -> window 20 (u=-60)");
            Assert.AreEqual(new Vector3(0, 0, 20), pts[1]);
            Assert.AreEqual(new Vector3(20, 0, 20), pts[2]);
            Assert.AreEqual(new Vector3(20, 0, 0), pts[3]);
        }

        [Test]
        public void KioskStandsTwoToThreeMetresAwayAndOffTheWalkway()
        {
            for (double u = 0; u < NSTrackGeometry.Perimeter; u += 2.5)
                foreach (int dir in new[] { 1, -1 })
                {
                    var feet = NSTrackGeometry.TrackPoint(u);
                    var k = NSKiosk.PositionFor(u, dir, 1.6f, 2.1f, 0f);
                    float d = Vector3.Distance(feet, k);
                    Assert.That(d, Is.InRange(2f, 3f), "kiosk distance at u=" + u + " dir=" + dir);
                    // nearest centreline point: the kiosk centre must be beyond the lane edge
                    float nearest = float.MaxValue;
                    for (double s = 0; s < NSTrackGeometry.Perimeter; s += 0.05)
                        nearest = Mathf.Min(nearest, Vector3.Distance(NSTrackGeometry.TrackPoint(s), k));
                    Assert.That(nearest, Is.GreaterThanOrEqualTo(NSTrackGeometry.LaneHalfWidth), "kiosk on the walkway at u=" + u + " dir=" + dir);
                    // inside the square (over the garden), never outside the rails
                    Assert.That(k.x, Is.InRange(0f, (float)NSTrackGeometry.SideLength));
                    Assert.That(k.z, Is.InRange(0f, (float)NSTrackGeometry.SideLength));
                }
        }
    }
}
