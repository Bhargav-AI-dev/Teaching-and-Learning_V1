using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    /// <summary>Socket ownership with synthetic objects (no scene).</summary>
    public sealed class EomSocketPlayModeTests
    {
        GameObject root;
        EomEquationSocket s1, s2;
        EomSymbolBlock b1, b2;
        EomBlockSnapController snap;

        EomSymbolBlock Block(string n, Vector3 p)
        {
            var g = new GameObject(n); g.transform.SetParent(root.transform);
            g.AddComponent<Rigidbody>(); g.AddComponent<BoxCollider>();
            var b = g.AddComponent<EomSymbolBlock>();
            b.SetHome(p, Quaternion.identity); b.ReturnHome(true);
            return b;
        }

        EomEquationSocket Socket(string n, Vector3 p)
        {
            var g = new GameObject(n); g.transform.SetParent(root.transform); g.transform.position = p;
            return g.AddComponent<EomEquationSocket>();
        }

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("SocketTest");
            s1 = Socket("s1", new Vector3(0, 1, 0)); s2 = Socket("s2", new Vector3(0.5f, 1, 0));
            b1 = Block("b1", new Vector3(0, 0, 0)); b2 = Block("b2", new Vector3(0.2f, 0, 0));
            snap = root.AddComponent<EomBlockSnapController>();
            snap.sockets.Add(s1); snap.sockets.Add(s2); snap.blocks.Add(b1); snap.blocks.Add(b2);
        }

        [TearDown] public void TearDown() { Object.Destroy(root); }

        [UnityTest]
        public IEnumerator OneBlock_CannotOccupyTwoSockets()
        {
            Assert.IsTrue(s1.TryClaim(b1));
            Assert.IsTrue(s2.TryClaim(b1), "moving to another socket releases the first");
            Assert.IsNull(s1.Occupant); Assert.AreEqual(b1, s2.Occupant); Assert.AreEqual(s2, b1.CurrentSocket);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FirstOccupant_SurvivesSecondClaim()
        {
            Assert.IsTrue(s1.TryClaim(b1));
            Assert.IsFalse(s1.TryClaim(b2));
            Assert.AreEqual(b1, s1.Occupant); Assert.IsNull(b2.CurrentSocket);
            // a released block that targets an occupied socket goes home instead
            Assert.IsTrue(snap.Grab(b2, 1));
            snap.Move(b2, s1.transform.position, Quaternion.identity);
            s2.gameObject.SetActive(false);
            Assert.IsFalse(snap.Release(b2));
            Assert.IsTrue(b2.Returning || b2.AtHome);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TwoHandRace_OnlyFirstHolds()
        {
            Assert.IsTrue(snap.Grab(b1, 0));
            Assert.IsFalse(snap.Grab(b1, 1));
            Assert.AreEqual(0, b1.HeldBy);
            snap.Move(b1, s1.transform.position, Quaternion.identity);
            Assert.IsTrue(snap.Release(b1));
            Assert.AreEqual(-1, b1.HeldBy);
            Assert.IsFalse(snap.Release(b1), "a second release callback does nothing");
            Assert.AreEqual(1, s1.ClaimCount);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Recovery_ReturnsHome_WithoutDuplicating()
        {
            var rec = root.AddComponent<EomBlockRecovery>(); rec.snap = snap;
            Assert.IsTrue(snap.Grab(b2, 1));
            snap.Move(b2, new Vector3(5, -10, 5), Quaternion.identity);
            rec.RecoverAll();
            for (float t = 0; t < 8f && !b2.AtHome; t += Time.deltaTime) yield return null;
            Assert.IsTrue(b2.AtHome);
            Assert.AreEqual(2, root.GetComponentsInChildren<EomSymbolBlock>().Length);
        }
    }
}