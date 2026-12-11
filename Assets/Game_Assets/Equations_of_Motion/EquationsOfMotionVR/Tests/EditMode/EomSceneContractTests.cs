using System.Linq;
using NUnit.Framework;
using TeachingAndLearning.EquationsOfMotion.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    public sealed class EomSceneContractTests
    {
        [Test]
        public void Validator_ReportsNoFailures()
        {
            var r = EomContentValidator.Run(true);
            Assert.IsTrue(r.Ok, string.Join("\n", r.Lines.Where(l => l.StartsWith("FAIL")).ToArray()));
        }

        [Test]
        public void SourceArt_Unchanged() { CollectionAssert.IsEmpty(EomSourceAssetManifest.VerifyHashes()); }

        [Test]
        public void RepeatedBuild_NoDuplicateRootsOrManagers()
        {
            var cfg = EomContentDataBuilder.Build(false);
            EomSceneBuilder.Build(cfg);
            var info = EomSceneBuilder.Build(cfg);
            var scene = EditorSceneManager.OpenScene(EomEditorPaths.ScenePath, OpenSceneMode.Single);
            Assert.AreEqual(1, scene.GetRootGameObjects().Count(g => g.name == EomSceneBuilder.RootName));
            Assert.AreEqual(1, Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<EomGameFlowController>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Count(l => l.type == LightType.Directional));
            Assert.AreEqual(EomEditorPaths.SceneGuid, info.Guid);
        }

        [Test]
        public void NoDependencyOnOtherLessons()
        {
            foreach (var asm in new[] { "TeachingAndLearning.EquationsOfMotion.Runtime", "TeachingAndLearning.EquationsOfMotion.Editor" })
            {
                var a = System.AppDomain.CurrentDomain.GetAssemblies().First(x => x.GetName().Name == asm);
                foreach (var r in a.GetReferencedAssemblies())
                    // TeachingAndLearning.StudentData is the shared student layer (who is playing, plans, session logs), not a lesson.
                    Assert.IsFalse(r.Name.StartsWith("TeachingAndLearning.") && !r.Name.StartsWith("TeachingAndLearning.EquationsOfMotion") && r.Name != "TeachingAndLearning.StudentData", asm + " references " + r.Name);
            }
        }
    }
}