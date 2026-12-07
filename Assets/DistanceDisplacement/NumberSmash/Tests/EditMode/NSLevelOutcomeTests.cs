using System.Collections.Generic;
using NUnit.Framework;

namespace DistanceDisplacement.NumberSmash.Tests
{
    /// <summary>
    /// The three levels: drives every walk with the same locomotion model the headset uses (72 Hz, full stick), punches each
    /// window only when the validator accepts it, and checks the exact distance and displacement. Window numbers are metres
    /// from START; START -> window 20 runs WEST.
    /// </summary>
    public class NSLevelOutcomeTests
    {
        sealed class Run
        {
            public NSJourneySnapshot Final;
            public readonly List<NSJourneySnapshot> AtHits = new List<NSJourneySnapshot>();
        }

        /// <summary>Plays a walk on the given tracker (a continuing walk keeps it; a fresh one resets it to START).</summary>
        static Run Play(NSTrialDefinition walk, NSJourneyTracker tracker)
        {
            Assert.IsNotNull(walk);
            var level = new NSLevelController();
            var validator = new NSStrikeValidator(new NSStrikeSettings());
            var run = new Run();
            if (!walk.Continues) tracker.Reset(walk.StartU);
            Assert.AreEqual(walk.StartU, tracker.U, 1e-9, walk.Id + " starts where the learner stands");
            level.Begin(walk);
            int frame = 0, guard = 0;
            while (!level.IsComplete && guard++ < 400000)
            {
                frame++;
                var c = level.CurrentConstraint(tracker.U);
                double d = NSLocomotionMath.ComputeDelta(tracker.U, 1f, 1f / 72f, NSComfortOptions.DefaultSpeed, c, true, true);
                if (d != 0.0) { tracker.Move(d); continue; }
                int station = level.NextSmashStation;
                Assert.GreaterOrEqual(station, 0, walk.Id + ": stuck without a target");
                var e = new NSStrikeEvidence
                {
                    StationId = station, GameplayActive = true, ControllerTracked = true, Contact = true, Rearmed = true,
                    PlayerU = tracker.U, HeadToGlassHorizontal = 0.8f, ApproachSpeed = 2.0f, GlassBroken = false,
                    Rule = level.RuleFor(station, tracker.U), Frame = frame
                };
                Assert.AreEqual(NSStrikeOutcome.Accepted, validator.TryAccept(e), "punch at window " + NSTrackGeometry.Label(station));
                Assert.IsTrue(level.RegisterHit(station));
                run.AtHits.Add(tracker.Snapshot);
            }
            Assert.IsTrue(level.IsComplete, walk.Id + " completes");
            run.Final = tracker.Snapshot;
            return run;
        }

        [Test]
        public void ExactlyThreeLevelsWithoutSubChallenges()
        {
            Assert.AreEqual(3, NSLevelData.LevelCount);
            Assert.IsNull(NSLevelData.Level(4));
            Assert.AreEqual(1, NSLevelData.Level(1).Parts.Length);
            Assert.AreEqual(1, NSLevelData.Level(2).Parts.Length);
            Assert.AreEqual(2, NSLevelData.Level(3).Parts.Length, "Level 3: to window 40, then on round to START");
            Assert.IsTrue(NSLevelData.Level(3).Parts[1].Walk.Continues);
            CollectionAssert.AreEqual(new[] { "l1_q_distance", "l1_q_back" }, new List<string>(NSLevelData.Level(1).QuestionIds()));
            CollectionAssert.AreEqual(new[] { "l2_q_displacement", "l2_q_lap" }, new List<string>(NSLevelData.Level(2).QuestionIds()));
            CollectionAssert.AreEqual(new[] { "l3_q_far_distance", "l3_q_far_displacement", "l3_q_lap_distance", "l3_q_lap_displacement", "l3_q_rule" },
                new List<string>(NSLevelData.Level(3).QuestionIds()));
        }

        [Test]
        public void L1_DistanceCountsTheWalkBack()
        {
            var t = new NSJourneyTracker();
            var r = Play(NSLevelData.Level(1).Parts[0].Walk, t);
            Assert.AreEqual(2, r.AtHits.Count, "window 15, then window 5");
            Assert.AreEqual(15, r.AtHits[0].Distance, 0.05);
            Assert.AreEqual(25, r.Final.Distance, 0.05, "walking back from 15 to 5 ADDS 10 m");
            Assert.AreEqual(5, r.Final.DisplacementMagnitude, 0.05);
            Assert.AreEqual(2, t.Legs.Count, "two legs: 15 m out, 10 m back");
            Assert.AreEqual(15, t.Legs[0].Length, 0.05);
            Assert.AreEqual(10, t.Legs[1].Length, 0.05);
        }

        [Test]
        public void L2_DisplacementIsTenMetresWest()
        {
            var r = Play(NSLevelData.Level(2).Parts[0].Walk, new NSJourneyTracker());
            Assert.AreEqual(20, r.AtHits[0].Distance, 0.05, "the corner");
            Assert.AreEqual(30, r.Final.Distance, 0.05);
            Assert.AreEqual(10, r.Final.DisplacementMagnitude, 0.05);
            Assert.AreEqual(NSDirection.West, r.Final.AxisDirection, "START -> 20 runs West, so window 10 is West of START");
            Assert.AreEqual("10 m West", r.Final.DisplacementText);
        }

        [Test]
        public void L3_FarCornerThenFullLap()
        {
            var t = new NSJourneyTracker();
            var a = Play(NSLevelData.Level(3).Parts[0].Walk, t);
            Assert.AreEqual(40, a.Final.Distance, 0.05);
            Assert.AreEqual(System.Math.Sqrt(800), a.Final.DisplacementMagnitude, 0.05, "about 28 m");
            Assert.AreEqual("28.3 m South-West", a.Final.DisplacementText);
            var b = Play(NSLevelData.Level(3).Parts[1].Walk, t);
            Assert.AreEqual(1, b.AtHits.Count, "one punch: the START window");
            Assert.AreEqual(80, b.Final.Distance, 0.05, "the odometer kept counting from 40 m");
            Assert.AreEqual(0, b.Final.DisplacementMagnitude, 0.05);
            Assert.LessOrEqual(b.Final.DisplacementMagnitude, b.Final.Distance, "displacement never exceeds distance");
        }

        /// <summary>Every tier's walks, played with the headset locomotion model: the measured distance and displacement
        /// match the walk's expected outcome and its measurement questions (stored values and the right option's text).</summary>
        [Test]
        public void EveryTierWalkMatchesItsQuestions()
        {
            var bank = NSQuestionBank.Defaults();
            for (int l = 1; l <= NSLevelData.LevelCount; l++)
                for (int tier = 1; tier <= NSLevelData.TierCount; tier++)
                {
                    var def = NSLevelData.Level(l, tier, null);
                    var t = new NSJourneyTracker();
                    foreach (var part in def.Parts)
                    {
                        var r = Play(part.Walk, t);
                        string at = part.Walk.Id + " (L" + l + " tier " + tier + ")";
                        Assert.AreEqual(part.Walk.Steps.Length, r.AtHits.Count, at + ": one punch per stop");
                        Assert.AreEqual(part.Walk.ExpectedDistance, r.Final.Distance, 0.05, at);
                        Assert.AreEqual(part.Walk.ExpectedDisplacementMagnitude, r.Final.DisplacementMagnitude, 0.05, at);
                        Assert.LessOrEqual(r.Final.DisplacementMagnitude, r.Final.Distance + 1e-6, at + ": displacement never exceeds distance");
                        foreach (var id in part.Questions)
                        {
                            var q = bank.Get(id);
                            Assert.IsNotNull(q, id);
                            Assert.AreEqual(part.Walk.Id, q.challenge, id);
                            Assert.AreEqual(r.Final.Distance, q.distance, 0.05, id + " distance");
                            Assert.AreEqual(r.Final.DisplacementMagnitude, q.displacement, 0.05, id + " displacement");
                            double value = q.field == "displacement" ? r.Final.DisplacementMagnitude : r.Final.Distance;
                            StringAssert.Contains(System.Math.Round(value).ToString(System.Globalization.CultureInfo.InvariantCulture) + " m", q.options[q.correct], id + ": the right option is the measured value");
                            if (l == 2) StringAssert.EndsWith(NSDirectionUtil.CompassWord(r.Final.DisplacementX, r.Final.DisplacementZ), q.options[q.correct], id + ": and its direction");
                        }
                    }
                }
        }

        [Test]
        public void TierWalksExactValues()
        {
            var cases = new[]
            {
                new { L = 1, T = 2, D = 50.0, S = 20.0, Dir = "20 m West" },
                new { L = 1, T = 3, D = 65.0, S = System.Math.Sqrt(425), Dir = "20.6 m South-West" },
                new { L = 2, T = 2, D = 30.0, S = System.Math.Sqrt(500), Dir = "22.4 m South-West" },
                new { L = 2, T = 3, D = 65.0, S = 25.0, Dir = "25 m South-West" },
                new { L = 3, T = 2, D = 50.0, S = 10.0, Dir = "10 m West" },
                new { L = 3, T = 3, D = 85.0, S = 25.0, Dir = "25 m South-West" },
            };
            foreach (var c in cases)
            {
                var r = Play(NSLevelData.Level(c.L, c.T, null).Parts[0].Walk, new NSJourneyTracker());
                Assert.AreEqual(c.D, r.Final.Distance, 0.05, "L" + c.L + " tier " + c.T);
                Assert.AreEqual(c.S, r.Final.DisplacementMagnitude, 0.05, "L" + c.L + " tier " + c.T);
                Assert.AreEqual(c.Dir, r.Final.DisplacementText, "L" + c.L + " tier " + c.T);
            }
        }

        [Test]
        public void WrongWindowIsRejectedAndTheTaskStays()
        {
            var level = new NSLevelController();
            level.Begin(NSLevelData.Level(1).Parts[0].Walk);
            Assert.AreEqual("Go to window 15 and PUNCH it", level.TaskLine());
            Assert.AreEqual(NSTargetRule.WrongTarget, level.RuleFor(NSLevelData.W(5), 5), "window 5 comes second");
            Assert.AreEqual(NSTargetRule.NotAtAnchor, level.RuleFor(NSLevelData.W(15), 12), "must stand at the window");
            Assert.IsFalse(level.RegisterHit(NSLevelData.W(5)));
            Assert.IsTrue(level.RegisterHit(NSLevelData.W(15)));
            Assert.AreEqual("Go to window 5 and PUNCH it", level.TaskLine());
        }

        [Test]
        public void HomeWindowIsProtectedUntilTheLap()
        {
            var level = new NSLevelController();
            level.Begin(NSLevelData.Level(1).Parts[0].Walk);
            Assert.IsFalse(level.HomeWindowActive);
            Assert.AreEqual(NSTargetRule.WrongTarget, level.RuleFor(0, 0), "START is not a target in Level 1");
            level.Begin(NSLevelData.Level(3).Parts[1].Walk);
            Assert.IsTrue(level.HomeWindowActive);
            Assert.AreEqual("Go round to START (window 0) and PUNCH it", level.TaskLine());
            Assert.AreEqual(NSTargetRule.RequiredNext, level.RuleFor(0, 80));
            Assert.AreEqual(NSTargetRule.NotAtAnchor, level.RuleFor(0, 78));
        }

        [Test]
        public void EveryLevelHasClearText()
        {
            for (int l = 1; l <= NSLevelData.LevelCount; l++)
            {
                var def = NSLevelData.Level(l);
                StringAssert.StartsWith("Level " + l + ":", def.Title);
                Assert.IsNotEmpty(def.Intro);
                Assert.IsNotEmpty(def.Learnt);
                foreach (var p in def.Parts) StringAssert.Contains("PUNCH", p.Walk.Task, p.Walk.Id);
            }
            StringAssert.Contains("Distance = the total length of the path you walk", NSLevelData.Level(1).Intro.Replace("<b>", "").Replace("</b>", ""));
            StringAssert.Contains("Odometer", NSLevelData.Level(1).Intro);
            StringAssert.Contains("W ←", NSLevelData.Level(2).Intro, "Level 2 points at the compass sign");
        }
    }
}
