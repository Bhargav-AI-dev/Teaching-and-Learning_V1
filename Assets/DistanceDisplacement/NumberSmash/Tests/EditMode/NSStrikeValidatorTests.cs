using NUnit.Framework;

namespace DistanceDisplacement.NumberSmash.Tests
{
    /// <summary>H01/H02/H04/H05 and PUNCH logic through NSStrikeValidator (the physical contact itself needs a headset).</summary>
    public class NSStrikeValidatorTests
    {
        static double U(int station) { return NSTrackGeometry.StationU(station); }

        static NSStrikeEvidence Valid(int station, double u, int frame = 1, float speed = 2.0f)
        {
            return new NSStrikeEvidence
            {
                StationId = station,
                GameplayActive = true,
                ControllerTracked = true,
                Contact = true,
                Rearmed = true,
                PlayerU = u,
                HeadToGlassHorizontal = 0.8f,
                ApproachSpeed = speed,
                GlassBroken = false,
                Rule = NSTargetRule.RequiredNext,
                Frame = frame
            };
        }

        [Test]
        public void HardNearPunchIsAccepted()
        {
            var v = new NSStrikeValidator(new NSStrikeSettings());
            Assert.AreEqual(NSStrikeOutcome.Accepted, v.TryAccept(Valid(5, U(5))));
            Assert.IsTrue(v.IsAccepted(5));
        }

        [Test]
        public void SoftTouchOnlyCracksTheGlass()
        {
            var v = new NSStrikeValidator(new NSStrikeSettings());
            Assert.AreEqual(NSStrikeSettings.NormalPunchSpeed, v.Settings.minPunchSpeed, 1e-6);
            Assert.AreEqual(NSStrikeOutcome.TooSoft, v.TryAccept(Valid(5, U(5), 1, 0.5f)), "slow push: crack + 'PUNCH it harder!'");
            Assert.IsFalse(v.IsAccepted(5), "the glass stays intact");
            Assert.AreEqual(NSStrikeOutcome.TooSoft, v.TryAccept(Valid(5, U(5), 2, 1.1f)), "just below 1.2 m/s");
            Assert.AreEqual(NSStrikeOutcome.Accepted, v.TryAccept(Valid(5, U(5), 3, 1.25f)), "a real punch");
        }

        [Test]
        public void EasyPunchAccessibilityThreshold()
        {
            var settings = new NSStrikeSettings { minPunchSpeed = NSStrikeSettings.EasyPunchSpeed };
            var v = new NSStrikeValidator(settings);
            Assert.AreEqual(NSStrikeOutcome.TooSoft, v.TryAccept(Valid(5, U(5), 1, 0.4f)));
            Assert.AreEqual(NSStrikeOutcome.Accepted, v.TryAccept(Valid(5, U(5), 2, 0.7f)));
        }

        [Test]
        public void H01_FarAwayContactNeverSmashes()
        {
            var v = new NSStrikeValidator(new NSStrikeSettings());
            var e = Valid(10, U(5));
            Assert.AreEqual(NSStrikeOutcome.TooFar, v.TryAccept(e), "player 10 m away along the track");
            e = Valid(10, U(10));
            e.HeadToGlassHorizontal = 2.5f;
            Assert.AreEqual(NSStrikeOutcome.TooFar, v.TryAccept(e), "room-scale lean/walk away from the window");
            e = Valid(10, U(10));
            e.Contact = false;
            Assert.AreEqual(NSStrikeOutcome.NoContact, v.TryAccept(e), "a ray/trigger with no physical contact");
        }

        [Test]
        public void H02_WrongStationOrOutOfOrderIsRejected()
        {
            var v = new NSStrikeValidator(new NSStrikeSettings());
            var e = Valid(4, U(4) + 1.5);
            Assert.AreEqual(NSStrikeOutcome.TooFar, v.TryAccept(e), "punching window 4 from 1.5 m along the track");
            e = Valid(3, U(3));
            e.Rule = NSTargetRule.WrongTarget;
            Assert.AreEqual(NSStrikeOutcome.WrongTarget, v.TryAccept(e), "out-of-order window");
            Assert.IsFalse(v.IsAccepted(3), "wrong window stays intact");
            e = Valid(5, U(5) - 0.1);
            e.Rule = NSTargetRule.NotAtAnchor;
            Assert.AreEqual(NSStrikeOutcome.NotAtAnchor, v.TryAccept(e));
        }

        [Test]
        public void ProximityIsLoopAwareAtNineteenToZero()
        {
            var v = new NSStrikeValidator(new NSStrikeSettings());
            Assert.AreEqual(NSStrikeOutcome.Accepted, v.TryAccept(Valid(0, NSTrackGeometry.Perimeter - 0.1)), "0.1 m before station 0 after a lap");
            v.ResetRound();
            int last = NSTrackGeometry.StationCount - 1;
            Assert.AreEqual(NSStrikeOutcome.Accepted, v.TryAccept(Valid(last, -NSTrackGeometry.StationSpacing)), "u = -5 m is window 75");
        }

        [Test]
        public void H04_DuplicateStrikesCountOnce()
        {
            var v = new NSStrikeValidator(new NSStrikeSettings());
            Assert.AreEqual(NSStrikeOutcome.Accepted, v.TryAccept(Valid(5, U(5), 42)));
            Assert.AreEqual(NSStrikeOutcome.AlreadyBroken, v.TryAccept(Valid(5, U(5), 42)), "second fist in the same frame");
            Assert.AreEqual(NSStrikeOutcome.AlreadyBroken, v.TryAccept(Valid(5, U(5), 43)), "later frame");
            var held = Valid(10, U(10), 44);
            held.Rearmed = false;
            Assert.AreEqual(NSStrikeOutcome.NotRearmed, v.TryAccept(held), "held overlap without pulling back");
            Assert.AreEqual(NSStrikeOutcome.Duplicate, v.TryAccept(Valid(10, U(10), 42)), "one accepted smash per frame");
        }

        [Test]
        public void H05_UntrackedResetOrModalNeverSmashes()
        {
            var v = new NSStrikeValidator(new NSStrikeSettings());
            var e = Valid(5, U(5));
            e.ControllerTracked = false;
            Assert.AreEqual(NSStrikeOutcome.Untracked, v.TryAccept(e));
            e = Valid(5, U(5));
            e.GameplayActive = false;
            Assert.AreEqual(NSStrikeOutcome.NotGameplay, v.TryAccept(e), "modal, pause, fade or reset");
            Assert.IsFalse(v.IsAccepted(5));
        }

        [Test]
        public void LocomotionCarryingAStillFistIsNotAStrike()
        {
            var v = new NSStrikeValidator(new NSStrikeSettings());
            var e = Valid(5, U(5), 1, 0f);   // rig motion subtracted: the hand itself did not move
            Assert.AreEqual(NSStrikeOutcome.NoIntent, v.TryAccept(e));
            Assert.AreEqual(NSStrikeOutcome.Accepted, v.TryAccept(Valid(5, U(5), 1, 1.5f)));
        }

        [Test]
        public void ResetRoundRestoresWindows()
        {
            var v = new NSStrikeValidator(new NSStrikeSettings());
            v.TryAccept(Valid(5, U(5), 1));
            v.ResetRound();
            Assert.IsFalse(v.IsAccepted(5));
            Assert.AreEqual(NSStrikeOutcome.Accepted, v.TryAccept(Valid(5, U(5), 1)));
        }
    }
}
