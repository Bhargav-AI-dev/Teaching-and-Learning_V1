using NUnit.Framework;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR.Tests
{
    public sealed class VelocityPhysicsTests
    {
        static VelocityTrainMotor Motor()
        {
            var m = new VelocityTrainMotor();
            m.Configure(VelocityMotorSettings.Default);
            m.ResetState(0f, 1, 0f);
            return m;
        }

        static void Run(VelocityTrainMotor m, float seconds, float dt = 0.02f)
        {
            int steps = Mathf.RoundToInt(seconds / dt);
            for (int i = 0; i < steps; i++) m.Step(dt);
        }

        [Test]
        public void RailDistanceMapsToWorldPositionAndDirection()
        {
            var go = new GameObject("Rail");
            try
            {
                go.transform.SetPositionAndRotation(new Vector3(1f, 0.5f, 2f), Quaternion.LookRotation(Vector3.right));
                var rail = go.AddComponent<VelocityRailPath>();
                rail.Configure("Test", -10f, 100f, 0.25f);
                Assert.That(Vector3.Distance(rail.EvaluatePosition(40f), new Vector3(11f, 0.5f, 2f)), Is.LessThan(1e-4f));
                Assert.That(Vector3.Distance(rail.EvaluatePosition(-8f), new Vector3(-1f, 0.5f, 2f)), Is.LessThan(1e-4f));
                Assert.That(Vector3.Dot(rail.EvaluateRotation(1) * Vector3.forward, Vector3.right), Is.GreaterThan(0.9999f));
                Assert.That(Vector3.Dot(rail.EvaluateRotation(-1) * Vector3.forward, Vector3.left), Is.GreaterThan(0.9999f));
                Assert.That(rail.DistanceOf(rail.EvaluatePosition(63.5f)), Is.EqualTo(63.5f).Within(1e-3f));
                Assert.IsTrue(rail.Contains(100f));
                Assert.IsFalse(rail.Contains(100.01f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ThrottleRaisesLowersHoldsAndClampsTargetSpeed()
        {
            var m = Motor();
            m.SetThrottle(1f);
            Run(m, 1f);
            Assert.That(m.TargetSpeed, Is.EqualTo(3f).Within(0.01f), "+1 throttle for 1 s adds 3 m/s to the target");
            m.SetThrottle(0f);
            Run(m, 2f);
            Assert.That(m.TargetSpeed, Is.EqualTo(3f).Within(0.01f), "centred stick holds the target");
            m.SetThrottle(-1f);
            Run(m, 0.5f);
            Assert.That(m.TargetSpeed, Is.EqualTo(1.5f).Within(0.01f));
            Run(m, 5f);
            Assert.That(m.TargetSpeed, Is.EqualTo(0f), "target never goes below zero");
            m.SetThrottle(1f);
            Run(m, 10f);
            Assert.That(m.TargetSpeed, Is.EqualTo(8f), "target clamps to the 8 m/s maximum");
            m.SetMaximumSpeedOverride(6f);
            Assert.That(m.TargetSpeed, Is.EqualTo(6f), "a variant speed limit clamps the target");
            m.SetMaximumSpeedOverride(60f);
            m.SetTargetSpeed(40f);
            Assert.That(m.TargetSpeed, Is.EqualTo(40f), "Level 1 race allows up to 60 m/s");
            m.LaunchAtTarget();
            Assert.That(m.CurrentSpeed, Is.EqualTo(40f), "race start: leaves the line at the set speed");
        }

        [Test]
        public void AccelerationAndBrakingReachBoundaryValuesWithoutOvershoot()
        {
            var m = Motor();
            m.SetTargetSpeed(4f);
            Run(m, 1f);
            Assert.That(m.CurrentSpeed, Is.EqualTo(2f).Within(0.01f), "2 m/s^2 acceleration");
            Run(m, 3f);
            Assert.That(m.CurrentSpeed, Is.EqualTo(4f).Within(1e-4f), "settles exactly on the target");
            m.SetTargetSpeed(0f);
            Run(m, 1f);
            Assert.That(m.CurrentSpeed, Is.EqualTo(1f).Within(0.01f), "3 m/s^2 braking");
            Run(m, 2f);
            Assert.That(m.CurrentSpeed, Is.EqualTo(0f), "never negative");
            m.ResetState(0f, 1, 8f);
            m.EngageEmergencyBrake();
            Run(m, 1f);
            Assert.That(m.CurrentSpeed, Is.EqualTo(0f), "8 m/s^2 emergency braking stops 8 m/s in 1 s");
            Assert.That(m.RailDistance, Is.EqualTo(4f).Within(0.1f), "and covers v^2/(2a) = 4 m");
        }

        [Test]
        public void MotionDisabledAdjustsTargetButDoesNotMove()
        {
            var m = Motor();
            m.MotionEnabled = false;
            m.SetThrottle(1f);
            Run(m, 1f);
            Assert.That(m.TargetSpeed, Is.EqualTo(3f).Within(0.01f));
            Assert.That(m.CurrentSpeed, Is.EqualTo(0f));
            Assert.That(m.RailDistance, Is.EqualTo(0f));
        }

        [Test]
        public void SignedMotionDisplacementAndDistanceTravelled()
        {
            var m = Motor();
            m.ResetState(10f, -1, 5f);
            Run(m, 2f);
            Assert.That(m.SignedVelocity, Is.EqualTo(-5f));
            Assert.That(m.RailDistance, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(m.Displacement, Is.EqualTo(-10f).Within(1e-3f));
            Assert.That(m.DistanceTravelled, Is.EqualTo(10f).Within(1e-3f));
        }

        [Test]
        public void ReversalFailsWhileMovingAndSucceedsAtRest()
        {
            var m = Motor();
            m.ResetState(0f, 1, 3f);
            Assert.IsFalse(m.TryReverse(), "moving at 3 m/s");
            Assert.That(m.DirectionSign, Is.EqualTo(1));
            m.ResetState(0f, 1, 0f);
            m.SetTargetSpeed(2f);
            Assert.IsFalse(m.TryReverse(), "at rest but with a target above the threshold");
            m.SetTargetSpeed(0.04f);
            Assert.IsTrue(m.TryReverse(), "current and target both at or below 0.05 m/s");
            Assert.That(m.DirectionSign, Is.EqualTo(-1));
        }

        [Test]
        public void SelectingTrainBDoesNotChangeTrainA()
        {
            var goA = new GameObject("A", typeof(Rigidbody));
            var goB = new GameObject("B", typeof(Rigidbody));
            var goR = new GameObject("Registry");
            try
            {
                var a = goA.AddComponent<VelocityTrainController>();
                var b = goB.AddComponent<VelocityTrainController>();
                a.Initialize(VelocityTrainId.A, null, null);
                b.Initialize(VelocityTrainId.B, null, null);
                a.Motor.ResetState(0f, 1, 4f);
                a.SetTargetSpeed(4f);
                var registry = goR.AddComponent<VelocityTrainRegistry>();
                registry.Configure(a, b);
                registry.Select(VelocityTrainId.B);
                registry.ApplyThrottle(1f);
                for (int i = 0; i < 50; i++) { a.Motor.Step(0.02f); b.Motor.Step(0.02f); }
                Assert.That(a.TargetSpeed, Is.EqualTo(4f).Within(1e-4f), "A keeps its own target");
                Assert.That(a.CurrentSpeed, Is.EqualTo(4f).Within(1e-4f), "A keeps moving, it is not paused");
                Assert.That(a.RailDistance, Is.EqualTo(4f).Within(1e-3f));
                Assert.That(b.TargetSpeed, Is.EqualTo(3f).Within(0.01f), "only the selected train receives throttle");
                Assert.IsTrue(b.Selected);
                Assert.IsFalse(a.Selected);
            }
            finally { Object.DestroyImmediate(goA); Object.DestroyImmediate(goB); Object.DestroyImmediate(goR); }
        }

        [Test]
        public void SameDirectionClosingSpeedIsTheMagnitudeDifference()
        {
            Assert.That(VelocityKinematics.ClosingSpeed(0f, 4f, -40f, 8f), Is.EqualTo(4f).Within(1e-5f), "B behind A, catching up");
            Assert.That(VelocityKinematics.ClosingSpeed(0f, 8f, -40f, 4f), Is.EqualTo(-4f).Within(1e-5f), "B slower: the gap grows");
        }

        [Test]
        public void OppositeDirectionClosingSpeedIsTheSumOfMagnitudes()
        {
            Assert.That(VelocityKinematics.OppositeDirectionClosingSpeed(5f, 5f), Is.EqualTo(10f));
            Assert.That(VelocityKinematics.ClosingSpeed(0f, 5f, 100f, -5f), Is.EqualTo(10f).Within(1e-5f));
            Assert.That(VelocityKinematics.ClosingSpeed(0f, 6f, 100f, -4f), Is.EqualTo(10f).Within(1e-5f));
        }

        [Test]
        public void PerpendicularEqualSpeedsHaveDifferentVelocities()
        {
            var east = VelocityKinematics.WorldVelocity(Vector3.right, 5f);
            var north = VelocityKinematics.WorldVelocity(Vector3.forward, 5f);
            Assert.That(east.magnitude, Is.EqualTo(north.magnitude).Within(1e-5f));
            Assert.IsFalse(VelocityKinematics.SameVelocity(east, north));
            Assert.That(Vector3.Angle(east, north), Is.EqualTo(90f).Within(1e-3f));
            Assert.That(VelocityKinematics.CompassWord(east), Is.EqualTo("east"));
            Assert.That(VelocityKinematics.CompassWord(north), Is.EqualTo("north"));
        }

        [Test]
        public void BrakingDistanceUsesVSquaredOverTwoA()
        {
            Assert.That(VelocityKinematics.BrakingDistance(8f, 8f), Is.EqualTo(4f).Within(1e-5f));
            Assert.That(VelocityKinematics.BrakingDistance(5f, 3f), Is.EqualTo(25f / 6f).Within(1e-5f));
            Assert.That(VelocityKinematics.BrakingDistance(0f, 3f), Is.EqualTo(0f));
            Assert.IsTrue(float.IsPositiveInfinity(VelocityKinematics.BrakingDistance(4f, 0f)), "zero deceleration never stops");
            Assert.IsTrue(float.IsPositiveInfinity(VelocityKinematics.BrakingDistance(4f, -2f)));
        }

        [Test]
        public void AverageVelocityIsZeroAfterRoundTripButAverageSpeedIsNot()
        {
            var m = Motor();
            m.ResetState(30f, 1, 5f);
            Run(m, 4f);
            m.ForceStop();
            Assert.IsTrue(m.TryReverse());
            m.SetTargetSpeed(5f);
            m.ResetState(m.RailDistance, -1, 5f);
            Run(m, 4f);
            float total = 40f, displacement = m.RailDistance - 30f;
            Assert.That(displacement, Is.EqualTo(0f).Within(0.05f));
            Assert.That(VelocityKinematics.AverageVelocity(displacement, 8f), Is.EqualTo(0f).Within(0.01f));
            Assert.That(VelocityKinematics.AverageSpeed(total, 8f), Is.EqualTo(5f).Within(1e-4f));
            Assert.That(VelocityKinematics.AverageVelocity(3f, 0f), Is.EqualTo(0f), "zero elapsed time is safe");
        }
    }
}