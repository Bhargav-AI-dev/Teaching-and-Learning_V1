using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Final exit hand-off. If <see cref="nextTopicSceneName"/> names a scene in the build it is loaded; otherwise the
    /// topic simply completes. The completion event is always invoked, guarded against listener exceptions.
    /// </summary>
    public sealed class EomNextTopicGateway : MonoBehaviour
    {
        public string nextTopicSceneName = string.Empty;
        public UnityEvent onTopicComplete = new UnityEvent();
        public bool LastInvocationLoadedScene { get; private set; }
        public int Invocations { get; private set; }

        public static bool SceneAvailable(string name)
        {
            return !string.IsNullOrWhiteSpace(name) && Application.CanStreamedLevelBeLoaded(name);
        }

        public void Invoke()
        {
            Invocations++;
            try { onTopicComplete.Invoke(); }
            catch (System.Exception e) { Debug.LogError("[Eom] completion listener failed: " + e); }
            LastInvocationLoadedScene = false;
            if (SceneAvailable(nextTopicSceneName))
            {
                LastInvocationLoadedScene = true;
                SceneManager.LoadScene(nextTopicSceneName);
            }
            else if (!string.IsNullOrWhiteSpace(nextTopicSceneName))
                Debug.LogWarning("[Eom] next topic scene '" + nextTopicSceneName + "' is not in the build; showing TOPIC COMPLETE instead.");
        }
    }
}