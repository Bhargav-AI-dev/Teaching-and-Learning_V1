using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Raises NextTopicRequested and, if the configured scene is in Build Settings, loads it. An empty or
    /// missing scene leaves the completion panel up with a clear warning.</summary>
    public sealed class SkyBridgeNextTopicRouter : MonoBehaviour
    {
        public UnityEvent NextTopicRequested = new UnityEvent();

        public string LastWarning { get; private set; } = "";

        public bool CanLoad(string sceneName) => !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);

        public bool Request(string sceneName)
        {
            NextTopicRequested.Invoke();
            if (string.IsNullOrEmpty(sceneName))
            {
                LastWarning = "No next scene is configured (SkyBridgeSettings.nextSceneName).";
                Debug.LogWarning("[Sky Bridge] " + LastWarning);
                return false;
            }
            if (!CanLoad(sceneName))
            {
                LastWarning = "Scene '" + sceneName + "' is not in Build Settings; add it there to continue to the next topic.";
                Debug.LogWarning("[Sky Bridge] " + LastWarning);
                return false;
            }
            LastWarning = "";
            SceneManager.LoadScene(sceneName);
            return true;
        }
    }
}
