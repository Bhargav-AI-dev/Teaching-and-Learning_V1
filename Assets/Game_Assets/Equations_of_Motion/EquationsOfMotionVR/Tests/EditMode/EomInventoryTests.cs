using System.Linq;
using NUnit.Framework;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    public sealed class EomInventoryTests
    {
        [Test]
        public void Inventory_Has21Blocks_WithSpecifiedCounts()
        {
            var inv = EomTokenInventory.Required();
            Assert.AreEqual(21, inv.Count);
            Assert.AreEqual(1, inv.Count(t => t == EomTokenId.V));
            Assert.AreEqual(2, inv.Count(t => t == EomTokenId.U));
            Assert.AreEqual(3, inv.Count(t => t == EomTokenId.A));
            Assert.AreEqual(2, inv.Count(t => t == EomTokenId.T));
            Assert.AreEqual(2, inv.Count(t => t == EomTokenId.S));
            Assert.AreEqual(3, inv.Count(t => t == EomTokenId.Equals));
            Assert.AreEqual(3, inv.Count(t => t == EomTokenId.Plus));
            foreach (var t in new[] { EomTokenId.VSquared, EomTokenId.USquared, EomTokenId.TSquared, EomTokenId.Half, EomTokenId.Two })
                Assert.AreEqual(1, inv.Count(x => x == t), t.ToString());
        }

        [Test]
        public void Inventory_EqualsUnionOfEquations()
        {
            foreach (var kv in EomTokenInventory.CountsFromEquations())
                Assert.AreEqual(kv.Value, EomTokenInventory.RequiredCount(kv.Key), kv.Key.ToString());
            Assert.IsTrue(EomTokenInventory.Matches(EomTokenInventory.Required()));
        }

        [Test]
        public void Inventory_RejectsMissingOrDuplicated()
        {
            var inv = EomTokenInventory.Required();
            inv.RemoveAt(0);
            Assert.IsFalse(EomTokenInventory.Matches(inv));
            inv.Add(EomTokenId.U);
            Assert.IsFalse(EomTokenInventory.Matches(inv));
        }

        [Test]
        public void ColourKeys_ComeFromTokenIdentity()
        {
            Assert.AreEqual(EomTokenInventory.ColorKey(EomTokenId.U), EomTokenInventory.ColorKey(EomTokenId.USquared));
            Assert.AreNotEqual(EomTokenInventory.ColorKey(EomTokenId.U), EomTokenInventory.ColorKey(EomTokenId.V));
        }
    }
}