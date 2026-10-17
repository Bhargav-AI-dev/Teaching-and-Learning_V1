using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR.Tests
{
    public sealed class VelocityObjectiveRuleTests
    {
        readonly List<Object> created = new List<Object>();

        [TearDown]
        public void Clean()
        {
            foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); created.Add(o); return o; }
        T Comp<T>() where T : Component { var go = new GameObject(typeof(T).Name); created.Add(go); return go.AddComponent<T>(); }

        VelocityObjectiveStatus Simulate(VelocityLevelObjectiveBase objective, VelocityFakeTrainView a, VelocityFakeTrainView b, float seconds, System.Action<float> script = null)
        {
            const float dt = 0.02f;
            float t = 0f;
            objective.Run(0f);
            while (t < seconds)
            {
                script?.Invoke(t);
                a.Advance(dt); b.Advance(dt);
                t += dt;
                var s = objective.Evaluate(a, b, t);
                if (s != VelocityObjectiveStatus.Running) return s;
            }
            return objective.Status;
        }

        VelocityLevel1CatchUpObjective Level1(float centre, float half, float limit = 60f)
        {
            var v = Make<VelocityLevelVariant>();
            v.checkpointCentre = centre; v.checkpointHalfWidth = half; v.timeLimitSeconds = limit;
            var o = Comp<VelocityLevel1CatchUpObjective>();
            o.Initialize(0, v, Make<VelocityTuningProfile>());
            return o;
        }

        [Test]
        public void Level1RaceRecordsFinishesAndKnowsWhichTrainIsFaster()
        {
            var v = Make<VelocityLevelVariant>();
            v.checkpointCentre = 280f; v.checkpointHalfWidth = 1.5f; v.timeLimitSeconds = 60f; v.startDistanceA = -50f; v.startDistanceB = -50f;
            var o = Comp<VelocityLevel1CatchUpObjective>();
            o.Initialize(0, v, Make<VelocityTuningProfile>());
            var a = new VelocityFakeTrainView(VelocityTrainId.A, -50f, 20f);
            var b = new VelocityFakeTrainView(VelocityTrainId.B, -50f, 40f);
            var status = Simulate(o, a, b, 40f, t =>
            {
                if (o.HasFinished(VelocityTrainId.A)) a.CurrentSpeed = 0f;
                if (o.HasFinished(VelocityTrainId.B)) b.CurrentSpeed = 0f;
            });
            Assert.That(status, Is.EqualTo(VelocityObjectiveStatus.Succeeded), "both trains reached the finish");
            Assert.IsTrue(o.HasQuestion);
            Assert.That(o.FinishTimeB, Is.EqualTo((280f - 11.9f + 50f) / 40f).Within(0.05f));
            Assert.That(o.FinishTimeA, Is.EqualTo((280f - 11.9f + 50f) / 20f).Within(0.05f));
            Assert.That(o.FasterTrain, Is.EqualTo(VelocityTrainId.B));
            Assert.That(o.CorrectAnswer, Is.EqualTo(1), "answer B");
        }

        [Test]
        public void Level1NeedsTwoDifferentSpeedsToStart()
        {
            var v = Make<VelocityLevelVariant>();
            v.checkpointCentre = 280f;
            var o = Comp<VelocityLevel1CatchUpObjective>();
            o.Initialize(0, v, Make<VelocityTuningProfile>());
            var a = new VelocityFakeTrainView(VelocityTrainId.A, -50f, 0f) { TargetSpeed = 20f };
            var b = new VelocityFakeTrainView(VelocityTrainId.B, -50f, 0f) { TargetSpeed = 20f };
            Assert.IsFalse(o.CanStart(a, b, out _), "equal speeds");
            b.TargetSpeed = 0f;
            Assert.IsFalse(o.CanStart(a, b, out _), "one train has no speed");
            b.TargetSpeed = 40f;
            Assert.IsTrue(o.CanStart(a, b, out _));
        }
        [Test]
        public void Level1WrongDirectionFails()
        {
            var o = Level1(50f, 8f);
            Assert.That(Simulate(o, new VelocityFakeTrainView(VelocityTrainId.A, 0f, 3f, -1), new VelocityFakeTrainView(VelocityTrainId.B, -40f, 6f), 5f), Is.EqualTo(VelocityObjectiveStatus.Failed));
            Assert.That(o.LastFailure.Cause, Is.EqualTo(VelocityFailureCause.WrongDirection));
            Assert.That(o.LastFailure.Train, Is.EqualTo(VelocityTrainId.A));
        }

        [Test]
        public void StationStopToleranceAndOverrunBoundaries()
        {
            var goal = new VelocityStationGoal();
            goal.Configure(150f, 0.35f, 4f, 1);
            var t = new VelocityFakeTrainView(VelocityTrainId.A, 150.34f, 0f);
            Assert.IsTrue(goal.IsStoppedAtMark(t));
            t.RailDistance = 150.36f;
            Assert.IsFalse(goal.IsStoppedAtMark(t));
            t.RailDistance = 149.66f;
            Assert.IsTrue(goal.IsStoppedAtMark(t));
            t.RailDistance = 150f; t.CurrentSpeed = 0.2f;
            Assert.IsFalse(goal.IsStoppedAtMark(t), "must be at rest");
            t.RailDistance = 153.9f;
            Assert.IsFalse(goal.HasOverrun(t));
            t.RailDistance = 154.1f;
            Assert.IsTrue(goal.HasOverrun(t));
            t.RailDistance = 150f; t.CurrentSpeed = 0f;
            Assert.IsTrue(goal.TryOpenGate(t));
            Assert.IsTrue(goal.GateOpened);
        }

        [Test]
        public void CrossingAllowsOneTrainAtATime()
        {
            var crossing = Comp<VelocityCrossingOccupancyController>();
            crossing.Configure(116f, 72f, 4f, VelocityCrossingOwner.B);
            var a = new VelocityFakeTrainView(VelocityTrainId.A, 50f, 6f);
            var b = new VelocityFakeTrainView(VelocityTrainId.B, 60f, 4f);
            Assert.That(crossing.Observe(a, b), Is.EqualTo(VelocityCrossingResult.Clear), "B enters on green");
            a.RailDistance = 100.2f;
            Assert.That(crossing.Observe(a, b), Is.EqualTo(VelocityCrossingResult.RedSignalA), "A reaches the crossing on red");
            crossing.Configure(116f, 72f, 4f, VelocityCrossingOwner.A);
            a.RailDistance = 50f;
            crossing.Observe(a, b);
            crossing.Toggle();
            crossing.Toggle();
            a.RailDistance = 101f;
            Assert.That(crossing.Observe(a, b), Is.EqualTo(VelocityCrossingResult.Conflict), "green for A while B is still inside: both occupied");
        }

        VelocityLevelVariant Level2Variant()
        {
            var v = Make<VelocityLevelVariant>();
            v.crossingDistanceA = 56f; v.crossingDistanceB = 60f; v.crossingHalfWidth = 4f; v.timeLimitSeconds = 90f;
            v.startDistanceA = 12f; v.startDistanceB = 16f;
            return v;
        }

        [Test]
        public void Level2DifferentSpeedsPassTheCrossingSafely()
        {
            var crossing = Comp<VelocityCrossingOccupancyController>();
            var o = Comp<VelocityLevel2DirectionDeliveryObjective>();
            o.ConfigureForTests(crossing);
            o.Initialize(1, Level2Variant(), Make<VelocityTuningProfile>());
            Assert.IsFalse(crossing.SignalsEnabled, "Level 2 has no signal");
            var a = new VelocityFakeTrainView(VelocityTrainId.A, 12f, 6f) { Axis = Vector3.right };
            var b = new VelocityFakeTrainView(VelocityTrainId.B, 16f, 16f) { Axis = Vector3.forward };
            var status = Simulate(o, a, b, 60f);
            Assert.That(status, Is.EqualTo(VelocityObjectiveStatus.Succeeded), o.LastFailure.Message);
            Assert.That(o.PassTimeB, Is.LessThan(o.PassTimeA), "the faster train cleared the crossing first");
        }

        [Test]
        public void Level2EqualSpeedsFromEqualDistancesCollide()
        {
            var crossing = Comp<VelocityCrossingOccupancyController>();
            var o = Comp<VelocityLevel2DirectionDeliveryObjective>();
            o.ConfigureForTests(crossing);
            o.Initialize(1, Level2Variant(), Make<VelocityTuningProfile>());
            var a = new VelocityFakeTrainView(VelocityTrainId.A, 12f, 10f) { Axis = Vector3.right };
            var b = new VelocityFakeTrainView(VelocityTrainId.B, 16f, 10f) { Axis = Vector3.forward };
            Assert.That(Simulate(o, a, b, 30f), Is.EqualTo(VelocityObjectiveStatus.Failed));
            Assert.That(o.LastFailure.Cause, Is.EqualTo(VelocityFailureCause.CrossingConflict));
        }

        [Test]
        public void Level2NeedsBothSpeedsToStart()
        {
            var o = Comp<VelocityLevel2DirectionDeliveryObjective>();
            o.Initialize(1, Level2Variant(), Make<VelocityTuningProfile>());
            var a = new VelocityFakeTrainView(VelocityTrainId.A, 8f, 0f) { TargetSpeed = 6f };
            var b = new VelocityFakeTrainView(VelocityTrainId.B, 12f, 0f) { TargetSpeed = 0f };
            Assert.IsFalse(o.CanStart(a, b, out _));
            b.TargetSpeed = 6f;
            Assert.IsTrue(o.CanStart(a, b, out _), "equal speeds are allowed - the learner may discover the collision");
        }
        [Test]
        public void CrossingSignalGoesGreenForTheFirstTrainToApproach()
        {
            var crossing = Comp<VelocityCrossingOccupancyController>();
            crossing.Configure(116f, 72f, 4f, VelocityCrossingOwner.None);
            var a = new VelocityFakeTrainView(VelocityTrainId.A, 40f, 6f);
            var b = new VelocityFakeTrainView(VelocityTrainId.B, 10f, 4f);
            crossing.AutoAssign(a, b);
            Assert.That(crossing.Owner, Is.EqualTo(VelocityCrossingOwner.None), "nobody close yet");
            a.RailDistance = 80f;
            crossing.AutoAssign(a, b);
            Assert.That(crossing.Owner, Is.EqualTo(VelocityCrossingOwner.A), "A came within 30 m first");
            b.RailDistance = 40f;
            crossing.AutoAssign(a, b);
            Assert.That(crossing.Owner, Is.EqualTo(VelocityCrossingOwner.A), "green stays with A until A has cleared");
            a.RailDistance = 112f; crossing.Observe(a, b);
            a.RailDistance = 140f; crossing.Observe(a, b);
            crossing.AutoAssign(a, b);
            Assert.That(crossing.Owner, Is.EqualTo(VelocityCrossingOwner.B), "A cleared, B gets green");
        }
        VelocityLevel3HeadOnRescueObjective Level3(out VelocityLevelVariant v)
        {
            v = Make<VelocityLevelVariant>();
            v.startDistanceA = 30f; v.directionA = 1; v.initialSpeedA = 5f;
            v.startDistanceB = 170f; v.directionB = -1; v.initialSpeedB = 5f;
            v.dangerCentre = 100f; v.dangerHalfWidth = 10f; v.brakingAllowance = 4f; v.timeLimitSeconds = 150f;
            var o = Comp<VelocityLevel3HeadOnRescueObjective>();
            o.Initialize(2, v, Make<VelocityTuningProfile>());
            return o;
        }

        [Test]
        public void Level3DetectsDangerZoneEntryBeforeContact()
        {
            var o = Level3(out _);
            var a = new VelocityFakeTrainView(VelocityTrainId.A, 30f, 5f);
            var b = new VelocityFakeTrainView(VelocityTrainId.B, 170f, 5f, -1);
            Assert.That(Simulate(o, a, b, 30f), Is.EqualTo(VelocityObjectiveStatus.Failed));
            Assert.That(o.LastFailure.Cause, Is.EqualTo(VelocityFailureCause.DangerZone));
            Assert.That(a.RailDistance + 11.9f, Is.LessThan(90.2f), "frozen at the zone edge, far before the trains meet");
        }

        [Test]
        public void Level3StoppingBothBeforeTheZoneSucceeds()
        {
            var o = Level3(out _);
            var a = new VelocityFakeTrainView(VelocityTrainId.A, 30f, 10f);
            var b = new VelocityFakeTrainView(VelocityTrainId.B, 170f, 10f, -1);
            var status = Simulate(o, a, b, 30f, t => { if (t >= 2.5f) { a.CurrentSpeed = 0f; b.CurrentSpeed = 0f; } });
            Assert.That(status, Is.EqualTo(VelocityObjectiveStatus.Succeeded), o.LastFailure.Message);
            Assert.That(o.MinimumGap, Is.GreaterThan(20f));
            Assert.That(o.LastSuccess.Debrief, Does.Contain("10 + 10 = 20 m/s"));
        }

        [Test]
        public void Level3StoppingWithoutMovingDoesNotCount()
        {
            var o = Level3(out _);
            var a = new VelocityFakeTrainView(VelocityTrainId.A, 30f, 0f);
            var b = new VelocityFakeTrainView(VelocityTrainId.B, 170f, 0f, -1);
            Assert.That(Simulate(o, a, b, 5f), Is.EqualTo(VelocityObjectiveStatus.Running), "the trains must first approach each other");
        }    }
}