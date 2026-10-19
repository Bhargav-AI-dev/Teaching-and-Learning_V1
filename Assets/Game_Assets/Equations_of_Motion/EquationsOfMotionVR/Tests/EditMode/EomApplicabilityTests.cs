using NUnit.Framework;
using Q = TeachingAndLearning.EquationsOfMotion.EomQuantity;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    public sealed class EomApplicabilityTests
    {
        static int K(params Q[] q) { return EomEquationApplicability.Mask(q); }

        [Test]
        public void DirectEquation_PerFamily()
        {
            CollectionAssert.AreEqual(new[] { EomEquationId.VelocityTime }, EomEquationApplicability.DirectEquations(K(Q.U, Q.A, Q.T), Q.V));
            CollectionAssert.AreEqual(new[] { EomEquationId.DisplacementTime }, EomEquationApplicability.DirectEquations(K(Q.U, Q.A, Q.T), Q.S));
            CollectionAssert.AreEqual(new[] { EomEquationId.VelocityDisplacement }, EomEquationApplicability.DirectEquations(K(Q.U, Q.A, Q.S), Q.V));
        }

        [Test]
        public void AmbiguousItems_AreDetected()
        {
            Assert.IsFalse(EomEquationApplicability.IsUnambiguous(K(Q.U, Q.A, Q.T, Q.S), Q.V), "two direct equations");
            Assert.IsFalse(EomEquationApplicability.IsUnambiguous(K(Q.U, Q.T), Q.V), "no direct equation");
        }

        [Test]
        public void AllBanks_AreUnambiguous_AndGalleryAvoidsZeroAcceleration()
        {
            foreach (var list in new[] { EomDefaultContent.EscapeProblems(), EomDefaultContent.GalleryProblems() })
                foreach (var d in list)
                {
                    Assert.GreaterOrEqual(d.variants.Count, 3);
                    foreach (var v in d.variants)
                    {
                        Assert.IsTrue(EomEquationApplicability.IsUnambiguous(v.knownMask, v.unknown), v.id);
                        if (d.family >= EomProblemFamily.GalleryVelocity) Assert.AreNotEqual(0.0, v.a, v.id);
                    }
                }
        }

        [Test]
        public void WrongChoice_ExplainsTheMissingVariable()
        {
            StringAssert.Contains("t", EomEquationApplicability.Explain(EomEquationId.VelocityTime, K(Q.U, Q.A, Q.S), Q.V));
            StringAssert.Contains("not given", EomEquationApplicability.Explain(EomEquationId.VelocityTime, K(Q.U, Q.A, Q.S), Q.V));
            StringAssert.Contains("does not contain v", EomEquationApplicability.Explain(EomEquationId.DisplacementTime, K(Q.U, Q.A, Q.T), Q.V));
        }
    }
}