using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DistanceDisplacement.Tests
{
    /// <summary>
    /// PlayMode test: loads the lesson scene and lets DDTestBot play all three levels (auto-walk, one wrong
    /// prediction, one wrong answer). Run from the Test Runner window or with -runTests -testPlatform PlayMode.
    /// </summary>
    public sealed class DDPlaythroughTest
    {
        const string Scene = "Assets/Scenes/Distance_And_Displacement.unity";
        const string Report = "Work/DistanceDisplacement/play-validation.log";

        [UnityTest, Timeout(1200000)]
        public IEnumerator FullLessonPlaythrough()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Scene, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            DDTestBot.Finished = false; DDTestBot.AnyFail = false;
            var bot = new GameObject("DD Test Bot").AddComponent<DDTestBot>();
            bot.quitWhenDone = false;
            bot.reportPath = Report;
            float start = Time.realtimeSinceStartup;
            while (!DDTestBot.Finished && Time.realtimeSinceStartup - start < 1100f) yield return null;
            Assert.IsTrue(DDTestBot.Finished, "The play-through did not finish in time.");
            Assert.IsFalse(DDTestBot.AnyFail, File.Exists(Report) ? File.ReadAllText(Report) : "no report");
        }
    }
}
