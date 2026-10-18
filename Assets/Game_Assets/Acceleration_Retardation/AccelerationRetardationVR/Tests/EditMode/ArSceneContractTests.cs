using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TeachingAndLearning.AccelerationRetardation.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.Tests
{
    /// <summary>Contract of the built scene and of the generator (no missing scripts, single listener, idempotence, protected source).</summary>
    public sealed class ArSceneContractTests
    {
        [Test]
        public void TargetScene_HasTheRequiredHierarchy_AndNoMissingScripts()
        {
            var r = ArAccelerationRetardationValidator.Run();
            Assert.IsEmpty(r.Failed, string.Join("\n", r.Failed.ToArray()));
            Assert.AreEqual(1, r.Cameras);
            Assert.AreEqual(1, r.AudioListeners, "only one active AudioListener exists");
            Assert.AreEqual(1, r.EventSystems);
            Assert.AreEqual(0, r.MissingScripts, "target scene has no missing scripts");
            Assert.AreEqual(0, r.MissingReferences);
        }

        [Test]
        public void SourceGlbAndMeta_AreByteIdentical_AndSceneGuidIsPreserved()
        {
            string glb = ArEditorPaths.Absolute(ArEditorPaths.SourceGlb);
            Assert.AreEqual(ArEditorPaths.SourceGlbSha256, ArSourceAssetManifest.Sha256OfFile(glb));
            StringAssert.Contains(ArEditorPaths.SourceGlbGuid, File.ReadAllText(ArEditorPaths.Absolute(ArEditorPaths.SourceGlbMeta)));
            Assert.AreEqual(ArEditorPaths.SceneGuid, AssetDatabase.AssetPathToGUID(ArEditorPaths.ScenePath));
        }

        [Test]
        public void BuildSettings_ContainTheTargetScene_AppendedWithoutReordering()
        {
            var before = new List<string>();
            foreach (var s in EditorBuildSettings.scenes) before.Add(s.path);
            int idx = before.IndexOf(ArEditorPaths.ScenePath);
            Assert.GreaterOrEqual(idx, 0, "scene is in Build Settings");
            Assert.AreEqual(before.Count - 1, idx, "appended at the end");
            Assert.AreEqual(1, before.FindAll(x => x == ArEditorPaths.ScenePath).Count, "no duplicate entry");
            ArAccelerationRetardationSceneBuilder.AppendToBuildSettings(ArEditorPaths.ScenePath);
            var after = new List<string>();
            foreach (var s in EditorBuildSettings.scenes) after.Add(s.path);
            CollectionAssert.AreEqual(before, after, "re-adding changes nothing");
        }

        [Test]
        public void GeneratedAssets_KeepTheRequiredFolderStructureAndFourAssemblies()
        {
            foreach (var f in new[] { "Art/Generated/Materials", "Art/Generated/Meshes", "Art/Generated/SourcePrefabs", "Audio/Generated", "Data", "Prefabs/Environment", "Prefabs/Interaction",
                "Prefabs/Rocket", "Prefabs/UI", "Scripts/Core", "Scripts/Data", "Scripts/Evaluation", "Scripts/Flow", "Scripts/Input", "Scripts/Presentation", "Scripts/Simulation", "Scripts/UI",
                "Editor", "Tests/EditMode", "Tests/PlayMode", "Settings", "Documentation" })
                Assert.IsTrue(AssetDatabase.IsValidFolder(ArEditorPaths.Root + "/" + f), f);
            foreach (var a in new[] { "Scripts/TeachingAndLearning.AccelerationRetardation.Runtime.asmdef", "Editor/TeachingAndLearning.AccelerationRetardation.Editor.asmdef",
                "Tests/EditMode/TeachingAndLearning.AccelerationRetardation.EditModeTests.asmdef", "Tests/PlayMode/TeachingAndLearning.AccelerationRetardation.PlayModeTests.asmdef" })
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Object>(ArEditorPaths.Root + "/" + a), a);
        }

        [Test]
        public void RepeatedBuild_CreatesNoDuplicateObjects()
        {
            var first = ArAccelerationRetardationSceneBuilder.Build();
            var second = ArAccelerationRetardationSceneBuilder.Build();
            Assert.AreEqual(first.Objects, second.Objects, "same object count after a rebuild");
            int roots = 0;
            foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects()) if (go.name == ArAccelerationRetardationSceneBuilder.RootName) roots++;
            Assert.AreEqual(1, roots);
            Assert.AreEqual(1, Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Length - CountLights("FloodLight") - CountLights("Flash"), "single directional light reused");
        }

        static int CountLights(string name)
        {
            int n = 0;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) if (l.name == name) n++;
            return n;
        }

        [Test]
        public void SourceImport_ProducesTheDocumentedStructure_AndOptimisedYardIsASmallFractionOfTheCatalogue()
        {
            var manifest = AssetDatabase.LoadAssetAtPath<ArSourceAssetManifestData>(ArEditorPaths.ManifestAsset);
            Assert.IsNotNull(manifest);
            Assert.AreEqual(1287, manifest.nodeCount);
            Assert.AreEqual(1023, manifest.sourceRendererCount);
            Assert.IsTrue(manifest.sceneIndexWasMissing);
            Assert.AreEqual(ArEditorPaths.SourceGlbSha256, manifest.sha256);
            var env = AssetDatabase.LoadAssetAtPath<GameObject>(ArEditorPaths.PrefabsEnvironment + "/" + ArLaunchSiteOptimizer.EnvironmentPrefabName);
            int renderers = env.GetComponentsInChildren<MeshRenderer>(true).Length;
            Assert.LessOrEqual(renderers, 12, "yard merged per material");
            Assert.AreEqual(0, env.GetComponentsInChildren<MeshCollider>(true).Length);
        }
    }
}
