using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Invoked on a 3/3 assessment. Raises the completion event and, only when a valid scene name is configured and
    /// loadable, loads it. With no valid next scene it never throws: the lesson shows TOPIC COMPLETE instead.
    /// </summary>
    public sealed class ArNextTopicGateway : MonoBehaviour
    {
        public UnityEvent onTopicComplete = new UnityEvent();
        /// <summary>Optional. Empty by default: no next scene is configured for this lesson.</summary>
        public string nextTopicSceneName = string.Empty;

        public bool Invoked { get; private set; }
        public bool LoadedNextScene { get; private set; }
        public string StatusMessage { get; private set; } = string.Empty;

        /// <summary>True when a next scene is configured and can be loaded.</summary>
        public bool HasValidNextScene()
        {
            return !string.IsNullOrEmpty(nextTopicSceneName) && Application.CanStreamedLevelBeLoaded(nextTopicSceneName);
        }

        /// <summary>Records completion, raises the event, then loads the next scene if possible. Returns true if a scene load was started.</summary>
        public bool Invoke()
        {
            Invoked = true;
            LoadedNextScene = false;
            try
            {
                if (onTopicComplete != null) onTopicComplete.Invoke();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Acceleration] topic-complete listener failed: " + e.Message);
            }

            if (HasValidNextScene())
            {
                StatusMessage = "NEXT TOPIC: " + nextTopicSceneName;
                try
                {
                    SceneManager.LoadScene(nextTopicSceneName);
                    LoadedNextScene = true;
                }
                catch (System.Exception e)
                {
                    StatusMessage = "TOPIC COMPLETE";
                    Debug.LogWarning("[Acceleration] could not load next topic: " + e.Message);
                }
            }
            else
            {
                StatusMessage = "TOPIC COMPLETE";
            }
            return LoadedNextScene;
        }
    }
}
