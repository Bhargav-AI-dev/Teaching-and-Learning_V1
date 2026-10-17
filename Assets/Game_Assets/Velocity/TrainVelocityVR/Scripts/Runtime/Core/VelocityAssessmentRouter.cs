using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.VelocityVR
{
    public enum VelocityAssessmentRoute { TopicComplete, ReviewFromLevel2, RestartFromLevel1 }

    /// <summary>
    /// Applies the exact score routes: 3 correct = topic complete, 2 = keep Level 1 and replay from Level 2,
    /// 0 or 1 = replay from Level 1. Also loads the next topic safely.
    /// </summary>
    public sealed class VelocityAssessmentRouter
    {
        bool warnedMissingScene;

        public static int Score(IReadOnlyList<int> answers, IReadOnlyList<int> correctChoices)
        {
            if (answers == null || correctChoices == null) return 0;
            int n = Mathf.Min(answers.Count, correctChoices.Count), score = 0;
            for (int i = 0; i < n; i++) if (answers[i] >= 0 && answers[i] == correctChoices[i]) score++;
            return score;
        }

        public static VelocityAssessmentRoute RouteForScore(int correct)
        {
            if (correct >= 3) return VelocityAssessmentRoute.TopicComplete;
            if (correct == 2) return VelocityAssessmentRoute.ReviewFromLevel2;
            return VelocityAssessmentRoute.RestartFromLevel1;
        }

        /// <summary>Resets only the required level range, clears quiz answers and returns the level to start
        /// (or -1 when the topic is complete).</summary>
        public int ApplyRoute(VelocityAssessmentRoute route, VelocitySessionProgress progress)
        {
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            switch (route)
            {
                case VelocityAssessmentRoute.TopicComplete:
                    return -1;
                case VelocityAssessmentRoute.ReviewFromLevel2:
                    progress.ResetCompletionFrom(1);
                    progress.ClearQuizAnswers();
                    progress.SetActiveLevel(1);
                    return 1;
                default:
                    progress.ResetCompletionFrom(0);
                    progress.ClearQuizAnswers();
                    progress.SetActiveLevel(0);
                    return 0;
            }
        }

        /// <summary>Loads the configured next topic if it exists in Build Settings; otherwise logs one warning and
        /// returns false so the completion screen stays open.</summary>
        public bool TryLoadNextTopic(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                if (!warnedMissingScene)
                {
                    warnedMissingScene = true;
                    Debug.LogWarning("[Velocity] Next topic scene '" + (sceneName ?? string.Empty) + "' is blank or not in Build Settings; the topic-complete screen stays open.");
                }
                return false;
            }
            SceneManager.LoadScene(sceneName);
            return true;
        }
    }
}