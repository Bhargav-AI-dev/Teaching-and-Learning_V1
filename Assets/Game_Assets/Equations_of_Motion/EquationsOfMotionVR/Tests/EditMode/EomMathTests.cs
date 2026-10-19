using System;
using NUnit.Framework;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    public sealed class EomMathTests
    {
        [Test] public void FinalVelocity_FromRest() { Assert.AreEqual(10.0, EomKinematicsMath.FinalVelocity(0, 2, 5), 1e-12); }
        [Test] public void Displacement_ZeroAcceleration_IsUt() { Assert.AreEqual(60.0, EomKinematicsMath.Displacement(15, 0, 4), 1e-12); }
        [Test] public void Displacement_WithAcceleration() { Assert.AreEqual(21.0, EomKinematicsMath.Displacement(4, 2, 3), 1e-12); }

        [Test]
        public void UpwardBall_TopPoint_VelocityZero_AccelerationStillMinusTen()
        {
            var v = EomDefaultContent.EscapeProblems()[2].variants[0];
            Assert.AreEqual(0.0, EomKinematicsMath.FinalVelocity(v.u, v.a, v.t), 1e-12);
            Assert.AreEqual(-10.0, v.a, "acceleration stays -10 m/s^2 at the highest point");
            Assert.AreEqual("upward", v.positiveDirection);
        }

        [Test]
        public void NoTimeEquation_ForwardRoot()
        {
            Assert.AreEqual(100.0, EomKinematicsMath.VelocitySquared(6, 2, 16), 1e-12);
            double v;
            Assert.IsTrue(EomKinematicsMath.TryForwardFinalVelocity(6, 2, 16, out v));
            Assert.AreEqual(10.0, v, 1e-12);
        }

        [Test]
        public void NegativeRadicand_IsRejected_NotHiddenByAbs()
        {
            double v;
            Assert.IsFalse(EomKinematicsMath.TryForwardFinalVelocity(2, -10, 5, out v));
            Assert.IsTrue(double.IsNaN(v));
        }

        [Test]
        public void SignedDisplacement_IsNotDistance()
        {
            // thrown up at 10 m/s, after 3 s: above the start? s = 30 - 45 = -15 m (below the start), though it travelled 5 + 20 = 25 m
            Assert.AreEqual(-15.0, EomKinematicsMath.Displacement(10, -10, 3), 1e-12);
            Assert.AreEqual(-20.0, EomKinematicsMath.FinalVelocity(10, -10, 3), 1e-12, "velocity is signed, speed would be 20");
        }

        [Test]
        public void NonFiniteInputs_Throw()
        {
            Assert.Throws<ArgumentException>(() => EomKinematicsMath.FinalVelocity(double.NaN, 1, 1));
            Assert.Throws<ArgumentException>(() => EomKinematicsMath.Displacement(1, double.PositiveInfinity, 1));
        }

        [Test]
        public void RetryBanks_MatchTheSpecification()
        {
            var e = EomDefaultContent.EscapeProblems();
            CollectionAssert.AreEqual(new[] { 10.0, 11.0, 14.0 }, e[0].variants.ConvertAll(EomKinematicsMath.Solve));
            CollectionAssert.AreEqual(new[] { 60.0, 60.0, 48.0 }, e[1].variants.ConvertAll(EomKinematicsMath.Solve));
            CollectionAssert.AreEqual(new[] { 0.0, 10.0, 5.0 }, e[2].variants.ConvertAll(EomKinematicsMath.Solve));
            var g = EomDefaultContent.GalleryProblems();
            Assert.AreEqual(25.0, EomKinematicsMath.Solve(g[0].variants[0]), 1e-12);
            Assert.AreEqual(21.0, EomKinematicsMath.Solve(g[1].variants[0]), 1e-12);
            CollectionAssert.AreEqual(new[] { 10.0, 8.0, 10.0 }, g[2].variants.ConvertAll(EomKinematicsMath.Solve));
        }

        [Test]
        public void WorkedSolution_ShowsSubstitution()
        {
            var v = EomDefaultContent.EscapeProblems()[0].variants[0];
            StringAssert.Contains("= 10 m/s", EomWorkedSolution.Substitution(v));
        }
    }
}