using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Raises NextTopicRequested and optionally loads a configured scene. A blank or missing scene keeps the
    /// Topic Complete panel open and logs one warning instead of throwing.</summary>
    public sealed class UniformMotionNextTopicRouter : MonoBehaviour
    {
        [SerializeField] internal string nextTopicSceneName = "";
        [SerializeField] internal UnityEvent nextTopicRequested = new UnityEvent();

        bool warned;

        public UnityEvent NextTopicRequested => nextTopicRequested;
        public string NextTopicSceneName { get => nextTopicSceneName; set => nextTopicSceneName = value; }

        /// <summary>Returns true when a scene load was started.</summary>
        public bool Request()
        {
            nextTopicRequested?.Invoke();
            if (string.IsNullOrWhiteSpace(nextTopicSceneName) || !Application.CanStreamedLevelBeLoaded(nextTopicSceneName))
            {
                if (!warned) Debug.LogWarning("[Uniform Motion VR] No next-topic scene is configured (or it is not in Build Settings); the Topic Complete panel stays open.");
                warned = true;
                return false;
            }
            SceneManager.LoadScene(nextTopicSceneName);
            return true;
        }
    }
}