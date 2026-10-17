using UnityEngine;

namespace DistanceDisplacement
{
    [CreateAssetMenu(menuName = "Distance And Displacement/Scoring Config", fileName = "ScoringConfig")]
    public sealed class DDScoringConfig : ScriptableObject
    {
        [Header("Level 1")] public int l1CorrectPrediction = 200;
        public int markerReached = 10;
        public int l1SecondPathBonus = 50;
        [Header("Level 2")] public int l2DisplacementPrediction = 200;
        public int l2QuizQuestion = 100;
        [Header("Level 3")] public int l3BothCorrect = 300;
        public int l3PartialCorrect = 100;
        [Header("Stars")] [Range(0f, 1f)] public float threeStars = 0.8f;
        [Range(0f, 1f)] public float twoStars = 0.5f;
    }
}
