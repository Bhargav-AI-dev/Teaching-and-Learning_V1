using NUnit.Framework;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.Tests
{
    public sealed class ArRocketKinematicsSolverTests
    {
        const double Dt = ArRocketKinematicsSolver.DefaultStep;
        const double Tol = 1e-9;

        [Test]
        public void Level1_ConstantPlusFour_Reaches20In5Seconds_Distance50()
        {
            var s = ArRocketKinematicsSolver.Run(ArRocketMotionState.Initial(0), 4.0, 250, Dt);
            Assert.AreEqual(20.0, s.Speed, Tol, "v = 0 + 4 x 5");
            Assert.AreEqual(5.0, s.Time, Tol);
            Assert.AreEqual(50.0, s.Distance, 1e-7, "distance = 1/2 a t^2");
        }

        [Test]
        public void Level2_Ramp_20To40In4Seconds_Distance120()
        {
            var s = ArRocketKinematicsSolver.Run(ArRocketMotionState.Initial(20), 5.0, 200, Dt);
            Assert.AreEqual(40.0, s.Speed, Tol);
            Assert.AreEqual(120.0, s.Distance, 1e-7);
        }

        [Test]
        public void Level2_Cruise_ZeroAcceleration_Holds40_For5Seconds_Adds200_TotalIs320()
        {
            var ramp = ArRocketKinematicsSolver.Run(ArRocketMotionState.Initial(20), 5.0, 200, Dt);
            var cruise = ArRocketKinematicsSolver.Run(ramp, 0.0, 250, Dt);
            Assert.AreEqual(40.0, cruise.Speed, Tol);
            Assert.AreEqual(0.0, cruise.Acceleration, Tol);
            Assert.AreEqual(200.0, cruise.Distance - ramp.Distance, 1e-7, "40 m/s for 5 s");
            Assert.AreEqual(320.0, cruise.Distance, 1e-7, "canonical total distance");
            Assert.AreEqual(9.0, cruise.Time, Tol);
        }

        [Test]
        public void Level3_Braking_40To5In7Seconds_MinusFive_Distance157_5()
        {
            var s = ArRocketKinematicsSolver.Run(ArRocketMotionState.Initial(40), -5.0, 350, Dt);
            Assert.AreEqual(5.0, s.Speed, Tol, "v = 40 - 5 x 7");
            Assert.AreEqual(157.5, s.Distance, 1e-7);
            Assert.AreEqual(-5.0, ArRocketKinematicsSolver.AverageAcceleration(40, s.Speed, s.Time), Tol, "(+5 - +40) / 7");
        }

        [Test]
        public void Speed_ClampsAtZero_AndNeverGoesNegative_DistanceNeverDecreases()
        {
            var s = ArRocketMotionState.Initial(5);
            double lastDistance = 0;
            for (int i = 0; i < 400; i++)
            {
                s = ArRocketKinematicsSolver.Step(s, -5.0, Dt);
                Assert.GreaterOrEqual(s.Speed, 0.0);
                Assert.GreaterOrEqual(s.Distance, lastDistance - 1e-12, "must not reverse");
                lastDistance = s.Distance;
            }
            Assert.AreEqual(0.0, s.Speed, 0.0);
            Assert.AreEqual(2.5, s.Distance, 1e-6, "v^2 / (2 a) = 25 / 10");
            Assert.AreEqual(0.0, s.Acceleration, 0.0, "applied acceleration is zero once stopped");
        }

        [Test]
        public void Step_UsesTrapezoidalDistance()
        {
            var s = ArRocketKinematicsSolver.Step(ArRocketMotionState.Initial(10), 2.0, Dt);
            Assert.AreEqual(10.04, s.Speed, Tol);
            Assert.AreEqual((10.0 + 10.04) * 0.5 * Dt, s.Distance, Tol);
        }

        [Test]
        public void Step_RejectsNonPositiveTimeStep()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ArRocketKinematicsSolver.Step(ArRocketMotionState.Initial(1), 1.0, 0.0));
        }

        [Test]
        public void FixedStepOutput_IsIndependentOfRenderFrameRate()
        {
            var patterns = new[] { 0.02, 0.04, 0.01, 1.0 / 60.0, 1.0 / 144.0, 0.1 };
            long referenceSteps = -1;
            ArRocketMotionState reference = default(ArRocketMotionState);
            foreach (double frame in patterns)
            {
                var go = new GameObject("clock");
                try
                {
                    var clock = go.AddComponent<ArSimulationClock>();
                    var state = ArRocketMotionState.Initial(0);
                    double elapsed = 0;
                    while (state.StepIndex < 250)
                    {
                        int n = clock.Advance(frame);
                        elapsed += frame;
                        for (int i = 0; i < n && state.StepIndex < 250; i++) state = ArRocketKinematicsSolver.Step(state, 4.0, Dt);
                        Assert.Less(elapsed, 20.0);
                    }
                    if (referenceSteps < 0) { referenceSteps = state.StepIndex; reference = state; }
                    Assert.AreEqual(reference.Speed, state.Speed, Tol, "frame " + frame);
                    Assert.AreEqual(reference.Distance, state.Distance, Tol, "frame " + frame);
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void Clock_Paused_ProducesNoSteps()
        {
            var go = new GameObject("clock");
            try
            {
                var clock = go.AddComponent<ArSimulationClock>();
                clock.paused = true;
                Assert.AreEqual(0, clock.Advance(5.0));
                Assert.AreEqual(0, clock.TotalSteps);
                clock.paused = false;
                Assert.AreEqual(5, clock.Advance(0.1));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void MissionControlMapper_MapsLeverRanges()
        {
            using (var data = new ArTestData())
            {
                var l3 = data.L3.Canonical;
                Assert.AreEqual(1.0, ArMissionControlMapper.NetAcceleration(data.L3, l3, ArTestData.Brake(0f)), Tol, "gravity only: +1");
                Assert.AreEqual(-6.0, ArMissionControlMapper.NetAcceleration(data.L3, l3, ArTestData.Brake(1f)), Tol, "available net: +1 to -6");
                Assert.AreEqual(-5.0, ArMissionControlMapper.NetAcceleration(data.L3, l3, ArTestData.Brake(6f / 7f)), 1e-6, "brake 6/7 gives -5");
            }
        }

        [Test]
        public void LandingAlignment_NeverTouchesVerticalSolver_AndAssistConverges()
        {
            var a = new ArLandingAlignmentSolver();
            a.Reset(5.5);
            for (int i = 0; i < 700; i++) a.Step(Dt, 0.0, true, 0.0);
            Assert.Less(System.Math.Abs(a.Offset), 0.05);
            a.Reset(2.0);
            for (int i = 0; i < 100; i++) a.Step(Dt, 0.0, false, 0.4);
            Assert.Greater(a.Offset, 2.5, "crosswind drifts toward +x without correction");
        }

        [Test]
        public void Controller_TelemetryMatchesSolverState_ExactlyAt10Hz_AndPauseAddsNothing()
        {
            using (var data = new ArTestData())
            {
                var go = new GameObject("sim");
                try
                {
                    var sim = go.AddComponent<ArRocketSimulationController>();
                    var v = data.L1.Canonical;
                    sim.Prepare(data.L1, v, Vector3.zero);
                    sim.accelerationProgram = s => 4.0;
                    sim.StartRun();
                    var cmd = ArTestData.Throttle((float)(4.0 / 6.0));
                    for (int i = 0; i < 100; i++) sim.StepOnce(cmd);
                    Assert.AreEqual(21, sim.recorder.Count, "t = 0 plus 20 samples for 2.0 s at 10 Hz");
                    for (int k = 0; k < sim.recorder.Count; k++)
                    {
                        var s = sim.recorder[k];
                        var st = ArRocketMotionState.Initial(0);
                        for (int i = 0; i < k * 5; i++) st = ArRocketKinematicsSolver.Step(st, 4.0, Dt);
                        Assert.AreEqual(st.Time, s.MissionTime, Tol, "time of sample " + k);
                        Assert.AreEqual(st.Speed, s.Speed, 0.0, "speed of sample " + k);
                        Assert.AreEqual(st.Distance, s.Distance, 0.0, "distance of sample " + k);
                    }
                    int before = sim.recorder.Count;
                    double t0 = sim.Current.Time;
                    sim.Paused = true;
                    sim.Tick(3.0, cmd);
                    Assert.AreEqual(before, sim.recorder.Count, "pause adds no samples");
                    Assert.AreEqual(t0, sim.Current.Time, 0.0, "pause adds no time");
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void Controller_PerFrameTick_EqualsStepCountTimesFixedStep()
        {
            using (var data = new ArTestData())
            {
                var go = new GameObject("sim");
                try
                {
                    var sim = go.AddComponent<ArRocketSimulationController>();
                    sim.Prepare(data.L1, data.L1.Canonical, Vector3.zero);
                    sim.accelerationProgram = s => 3.0;
                    sim.StartRun();
                    for (int i = 0; i < 100; i++) sim.Tick(1.0 / 50.0, ArTestData.Throttle(0.5f));
                    Assert.AreEqual(100, sim.Current.StepIndex);
                    Assert.AreEqual(2.0, sim.Current.Time, Tol);
                    Assert.AreEqual(6.0, sim.Current.Speed, 1e-9, "a = 0.5 x 6 = 3 for 2 s");
                }
                finally { Object.DestroyImmediate(go); }
            }
        }
    }
}
