using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>One curated, validated challenge. Values are metres, seconds and metres per second.</summary>
    [CreateAssetMenu(menuName = "Uniform Motion VR/Challenge Variant", fileName = "UniformMotionVariant")]
    public sealed class UniformMotionChallengeVariant : ScriptableObject
    {
        [Tooltip("Stable identifier used by the variant deck and progress history.")]
        public string id = "L1_A";
        public UniformMotionLevelId level;

        [Header("Level 1 - stationary target")]
        public float distance = 6f;
        public float ballSpeed = 3f;
        [Tooltip("Answer choices in seconds; exactly one equals distance / speed.")]
        public float[] timeOptions = { 2f, 18f, 0.5f, 3f };

        [Header("Levels 2 and 3 - target on the measured rail")]
        [Tooltip("Starting coordinate on the metre ruler.")]
        public float x0 = 4f;
        [Tooltip("Signed velocity along the ruler (positive = towards larger ruler numbers).")]
        public float velocity = 2f;
        [Tooltip("Level 2: length of the demonstration run that the learner observes.")]
        public float observeSeconds = 2f;
        [Tooltip("Time horizon T at which the ball and target must meet.")]
        public float horizon = 3f;
        [Tooltip("When true the ruler counts from right to left.")]
        public bool rulerReversed;

        [Header("Visible layout")]
        [Range(0, 2)] public int layoutIndex;
        [Tooltip("Forward/back shift of the measured rail (metres).")]
        public float railDepthOffset;
        [Tooltip("Level 1: angular shift of the three target slots (degrees).")]
        public float slotYawOffset;

        public float CorrectTime => UniformMotionMath.TravelTime(distance, ballSpeed);
        public float Displacement => UniformMotionMath.Displacement(velocity, horizon);
        public float CorrectPosition => UniformMotionMath.FuturePosition(x0, velocity, horizon);
        public bool IsLevel1 => level == UniformMotionLevelId.Level1StationaryTargets;
    }
}