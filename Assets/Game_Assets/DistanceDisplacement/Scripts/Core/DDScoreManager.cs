using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>Score and maximum per level, and the star rule (at least 80 % of the maximum is three stars).</summary>
    public sealed class DDScoreManager : MonoBehaviour
    {
        public DDScoringConfig config;
        public int[] score = new int[3];
        public int[] maximum = new int[3];

        public DDScoringConfig Config => config;
        public int Total { get { int t = 0; foreach (int s in score) t += s; return t; } }

        public void ResetLevel(int level, int max)
        {
            score[level] = 0;
            maximum[level] = Mathf.Max(1, max);
        }

        public void Add(int level, int points, string reason)
        {
            if (level < 0 || level > 2 || points == 0) return;
            score[level] += points;
            Debug.Log("[DD] +" + points + " (" + reason + ") level " + (level + 1) + " = " + score[level]);
            DDEventBus.RaiseScore(level, points, reason);
        }

        public float Ratio(int level) => maximum[level] <= 0 ? 0f : score[level] / (float)maximum[level];

        public int Stars(int level)
        {
            float r = Ratio(level);
            float three = config != null ? config.threeStars : 0.8f;
            float two = config != null ? config.twoStars : 0.5f;
            return r >= three ? 3 : r >= two ? 2 : 1;
        }
    }
}
