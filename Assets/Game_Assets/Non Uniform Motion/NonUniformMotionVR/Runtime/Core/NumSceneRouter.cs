using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Final assessment routing: 3/3 next topic, 2/3 Level 2, 0-1/3 Level 1. A blank or unbuilt next-topic
    /// scene never throws: the completion panel is shown and <see cref="LessonCompleted"/> is raised instead.</summary>
    public sealed class NumSceneRouter : MonoBehaviour
    {
        public string nextTopicSceneName = "";
        public event Action LessonCompleted;
        public event Action<string> NextTopicLoading;

        public static NumRouteDestination Route(int score)
        {
            if (score >= 3) return NumRouteDestination.NextTopic;
            if (score == 2) return NumRouteDestination.RestartLevel2;
            return NumRouteDestination.RestartLevel1;
        }

        public bool NextTopicAvailable
        {
            get
            {
                if (string.IsNullOrWhiteSpace(nextTopicSceneName)) return false;
                try { return Application.CanStreamedLevelBeLoaded(nextTopicSceneName); }
                catch { return false; }
            }
        }

        /// <summary>Returns true when a scene load was started; false when the safe completion fallback applies.</summary>
        public bool GoToNextTopic()
        {
            LessonCompleted?.Invoke();
            if (!NextTopicAvailable) return false;
            NextTopicLoading?.Invoke(nextTopicSceneName);
            SceneManager.LoadScene(nextTopicSceneName);
            return true;
        }
    }
}