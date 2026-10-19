using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using T = TeachingAndLearning.EquationsOfMotion.EomTokenId;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    public sealed class EomTokenValidatorTests
    {
        static List<EomTokenId?> L(params T[] t) { return t.Select(x => (EomTokenId?)x).ToList(); }
        static EomRowCheck V(EomEquationId id, params T[] t) { return EomEquationTokenValidator.Validate(id, L(t)); }

        [Test]
        public void CanonicalSequences_Pass()
        {
            foreach (var e in EomEquationDefinition.All)
            {
                var r = EomEquationTokenValidator.Validate(e.Id, e.Canonical.Select(x => (EomTokenId?)x).ToList());
                Assert.IsTrue(r.Correct, e.Display); Assert.IsTrue(r.Canonical);
            }
        }

        [Test] public void Row1_ta_Accepted() { var r = V(EomEquationId.VelocityTime, T.V, T.Equals, T.U, T.Plus, T.T, T.A); Assert.IsTrue(r.Correct); Assert.IsFalse(r.Canonical); }
        [Test] public void Row2_tu_Accepted() { Assert.IsTrue(V(EomEquationId.DisplacementTime, T.S, T.Equals, T.T, T.U, T.Plus, T.Half, T.A, T.TSquared).Correct); }

        [Test]
        public void Row2_AllPermutationsOfHalfATSquared_Accepted()
        {
            var f = new[] { T.Half, T.A, T.TSquared };
            foreach (var p in new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } })
                Assert.IsTrue(V(EomEquationId.DisplacementTime, T.S, T.Equals, T.U, T.T, T.Plus, f[p[0]], f[p[1]], f[p[2]]).Correct);
        }

        [Test]
        public void Row3_PermutationsOf2as_Accepted()
        {
            Assert.IsTrue(V(EomEquationId.VelocityDisplacement, T.VSquared, T.Equals, T.USquared, T.Plus, T.S, T.A, T.Two).Correct);
            Assert.IsTrue(V(EomEquationId.VelocityDisplacement, T.VSquared, T.Equals, T.USquared, T.Plus, T.A, T.Two, T.S).Correct);
        }

        [Test]
        public void TermOrderAndEqualityAreFixed()
        {
            Assert.IsFalse(V(EomEquationId.VelocityTime, T.V, T.Equals, T.A, T.T, T.Plus, T.U).Correct, "additive term order is fixed");
            Assert.IsFalse(V(EomEquationId.VelocityTime, T.U, T.Plus, T.A, T.T, T.Equals, T.V).Correct, "equality structure is fixed");
        }

        [Test]
        public void Row2_MissingHalf_Rejected()
        {
            var r = V(EomEquationId.DisplacementTime, T.S, T.Equals, T.U, T.T, T.Plus, T.Two, T.A, T.TSquared);
            Assert.IsFalse(r.Correct); StringAssert.Contains("half", r.Message);
        }

        [Test]
        public void Row2_TInsteadOfTSquared_Rejected()
        {
            var r = V(EomEquationId.DisplacementTime, T.S, T.Equals, T.U, T.T, T.Plus, T.Half, T.A, T.T);
            Assert.IsFalse(r.Correct); StringAssert.Contains("t\u00b2", r.Message);
        }

        [Test]
        public void Row3_UnsquaredVelocities_Rejected()
        {
            Assert.IsFalse(V(EomEquationId.VelocityDisplacement, T.V, T.Equals, T.USquared, T.Plus, T.Two, T.A, T.S).Correct);
            Assert.IsFalse(V(EomEquationId.VelocityDisplacement, T.VSquared, T.Equals, T.U, T.Plus, T.Two, T.A, T.S).Correct);
        }

        [Test]
        public void Row1_TimeSquaredInVelocity_Rejected()
        {
            Assert.IsFalse(V(EomEquationId.VelocityTime, T.V, T.Equals, T.U, T.Plus, T.A, T.TSquared).Correct);
        }

        [Test]
        public void IncompleteRow_ReportsIncomplete()
        {
            var slots = EomEquationDefinition.VelocityTime.Canonical.Select(x => (EomTokenId?)x).ToList();
            slots[3] = null;
            Assert.AreEqual(EomRowVerdict.Incomplete, EomEquationTokenValidator.Validate(EomEquationId.VelocityTime, slots).Verdict);
        }
    }
}