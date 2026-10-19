using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TeachingAndLearning.VRLaunch.Tests
{
    public sealed class VrLaunchPlayTests
    {
        static IEnumerator Load(string path)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return null;
#endif
            yield return null; yield return null;
        }

        [TearDown] public void TearDown() { VrSimulatorGate.HeadsetOverride = null; }

        [UnityTest]
        public IEnumerator DistanceTimeGraph_NoHeadset_SimulatorOn()
        {
            VrSimulatorGate.HeadsetOverride = () => false;
            yield return Load("Assets/Scenes/Distance_Time_Graph.unity");
            var gate = Object.FindAnyObjectByType<VrSimulatorGate>();
            Assert.IsTrue(gate.SimulatorEnabled); Assert.IsTrue(gate.simulator.activeSelf);
        }

        [UnityTest]
        public IEnumerator DistanceTimeGraph_Headset_SimulatorStaysOff()
        {
            VrSimulatorGate.HeadsetOverride = () => true;
            yield return Load("Assets/Scenes/Distance_Time_Graph.unity");
            var gate = Object.FindAnyObjectByType<VrSimulatorGate>();
            Assert.IsFalse(gate.SimulatorEnabled); Assert.IsFalse(gate.simulator.activeSelf);
        }

        [UnityTest]
        public IEnumerator DirectionOrigin_DesktopFallback_KeepsTheOriginalView()
        {
            yield return Load("Assets/Scenes/Direction_Origin.unity");
            var rig = Object.FindAnyObjectByType<VrBasicRig>();
            Assert.IsNotNull(rig);
            Assert.AreEqual(1.6f, rig.head.transform.localPosition.y, 1e-4f);
            Assert.IsTrue(rig.head.enabled);
        }
    }
}