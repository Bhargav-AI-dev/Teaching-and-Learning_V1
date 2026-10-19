using System.Linq;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Management;

namespace TeachingAndLearning.VRLaunch.Tests
{
    public sealed class VrLaunchEditTests
    {
        [Test]
        public void AutoStart_SkipsBatchMode_AndRunningSessions()
        {
            var m = ScriptableObject.CreateInstance<XRManagerSettings>();
            Assert.IsFalse(VrAutoStart.ShouldAttempt(true, m), "batch mode");
            Assert.IsFalse(VrAutoStart.ShouldAttempt(false, null), "no manager");
            Assert.IsFalse(VrAutoStart.ShouldAttempt(false, m), "no loaders");
            Object.DestroyImmediate(m);
        }

        [Test]
        public void StandaloneManager_HasTheOpenXRLoader()
        {
            var gs = UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            Assert.IsNotNull(gs); Assert.IsNotNull(gs.Manager);
            Assert.IsTrue(gs.Manager.activeLoaders.Any(l => l != null && l.GetType().Name == "OpenXRLoader"));
        }

        [Test]
        public void DirectionOrigin_HasTrackedHeadAndControllers()
        {
            var scene = EditorSceneManager.OpenScene(EditorTools.VrLaunchSceneSetup.DirectionOrigin, OpenSceneMode.Single);
            var origin = Object.FindObjectsByType<XROrigin>(FindObjectsInactive.Include);
            Assert.AreEqual(1, origin.Length);
            Assert.IsNotNull(origin[0].Camera.GetComponent<TrackedPoseDriver>());
            Assert.AreEqual(3, Object.FindObjectsByType<TrackedPoseDriver>(FindObjectsInactive.Include).Length, "head + two controllers");
            Assert.IsNotNull(Object.FindAnyObjectByType<VrBasicRig>(FindObjectsInactive.Include));
            Assert.AreEqual(1, Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include).Length);
        }

        [Test]
        public void DistanceTimeGraph_SimulatorIsGated()
        {
            EditorSceneManager.OpenScene(EditorTools.VrLaunchSceneSetup.DistanceTimeGraph, OpenSceneMode.Single);
            var gate = Object.FindAnyObjectByType<VrSimulatorGate>(FindObjectsInactive.Include);
            Assert.IsNotNull(gate); Assert.IsNotNull(gate.simulator);
            Assert.IsFalse(gate.simulator.activeSelf, "saved inactive so it can never remove a real headset");
        }

        [Test]
        public void EveryLessonScene_HasATrackedCamera()
        {
            foreach (var s in new[] { "Acceleration_Retardation", "Direction_Origin", "Distance_And_Displacement", "Distance_Time_Graph", "Equations_of_Motion", "Non_Unifrom_Motion", "Rest_and_Motion", "Speed", "Unfirom_Motion", "Velocity", "Velocity_Time_Graph" })
            {
                EditorSceneManager.OpenScene("Assets/Scenes/" + s + ".unity", OpenSceneMode.Single);
                var tracked = Object.FindObjectsByType<TrackedPoseDriver>(FindObjectsInactive.Include);
                Assert.IsTrue(tracked.Any(t => t.GetComponent<Camera>() != null), s + " has a head-tracked camera");
                Assert.GreaterOrEqual(tracked.Count(t => t.GetComponent<Camera>() == null), 2, s + " has two tracked controllers");
                Assert.AreEqual(1, Object.FindObjectsByType<XROrigin>(FindObjectsInactive.Include).Length, s + " has one XR Origin");
            }
        }
    }
}