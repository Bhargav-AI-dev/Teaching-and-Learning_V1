using System.Collections.Generic;
using NUnit.Framework;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    public sealed class EomVariantTests
    {
        static readonly List<string> Ids = new List<string> { "a", "b", "c" };

        [Test]
        public void UnseenFirst_ThenNoImmediateRepeat()
        {
            var h = new EomVariantHistory { seed = 3 };
            h.MarkUsed("k", "a");
            var seen = new HashSet<string> { "a" };
            string prev = "a";
            for (int i = 0; i < 2; i++) { var n = h.Next("k", Ids); Assert.AreNotEqual(prev, n); Assert.IsTrue(seen.Add(n), "unseen before cycling"); prev = n; }
            for (int i = 0; i < 30; i++) { var n = h.Next("k", Ids); Assert.AreNotEqual(prev, n, "never the immediately previous id"); prev = n; }
        }

        [Test]
        public void Deterministic_ForSeed()
        {
            var a = new EomVariantHistory { seed = 11 }; var b = new EomVariantHistory { seed = 11 };
            for (int i = 0; i < 10; i++) Assert.AreEqual(a.Next("x", Ids), b.Next("x", Ids));
        }

        [Test]
        public void Persistence_RoundTrip()
        {
            var p = new EomSessionProgress();
            p.history.MarkUsed("escape-FinalVelocity", "E-FV-1");
            p.escapeSolved.Add("FinalVelocity");
            var back = UnityEngine.JsonUtility.FromJson<EomSessionProgress>(UnityEngine.JsonUtility.ToJson(p));
            Assert.AreEqual("E-FV-1", back.history.Last("escape-FinalVelocity"));
            CollectionAssert.Contains(back.escapeSolved, "FinalVelocity");
            Assert.IsFalse(back.MarkSolved(back.escapeSolved, "FinalVelocity"), "solved ids never count twice");
        }

        [Test]
        public void Layouts_ChangeRowsAndPositions()
        {
            var a = EomAssemblyLayout.Generate(0, 9); var b = EomAssemblyLayout.Generate(1, 9);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, a.rowOrder);
            CollectionAssert.AreNotEqual(a.rowOrder, b.rowOrder);
            CollectionAssert.AreNotEqual(a.trayCellOfBlock, b.trayCellOfBlock);
            CollectionAssert.AreEquivalent(System.Linq.Enumerable.Range(0, 21), b.trayCellOfBlock, "every block gets a distinct cell");
        }

        [Test]
        public void GalleryArrangement_AlwaysChanges()
        {
            int[] prev = null;
            for (int i = 0; i < 20; i++) { var a = EomGalleryTargetLayout.Arrange(9, i, prev); Assert.IsFalse(EomGalleryTargetLayout.Same(a, prev)); prev = a; }
        }
    }
}