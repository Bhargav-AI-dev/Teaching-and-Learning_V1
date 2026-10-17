using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Tolerances, limits, clock settings, accessibility defaults and next-topic configuration.</summary>
    [CreateAssetMenu(menuName = "Uniform Motion VR/Game Settings", fileName = "UniformMotionGameSettings")]
    public sealed class UniformMotionGameSettings : ScriptableObject
    {
        [Header("Evaluation")]
        [Tooltip("Largest accepted marker error in metres (Levels 2 and 3).")]
        public float positionTolerance = 0.25f;
        [Tooltip("Largest accepted time error in seconds (Level 1 prediction and interception timing).")]
        public float timeTolerance = 0.15f;
        [Tooltip("Tolerances are multiplied by this when the learner turns on generous tolerance.")]
        public float generousMultiplier = 2f;
        public float markerStep = 0.5f;

        [Header("Lane and bodies")]
        public float railLength = 12f;
        public float laneHeight = 1.2f;
        public float ballRadius = 0.1f;
        public float targetFaceRadius = 0.5f;
        public float minBallSpeed = 0.5f;
        public float maxBallSpeed = 8f;
        public float maxLevel1Distance = 13f;
        public float minTargetSpeed = 0.25f;

        [Header("Aim (Level 1)")]
        public float aimSnapDegrees = 12f;
        public float generousAimSnapDegrees = 20f;

        [Header("Clock and pacing")]
        public float clockStepSeconds = 1f / 120f;
        public float maxFrameSeconds = 0.1f;
        public float timeoutPadding = 3f;
        public float postHitHoldSeconds = 0.9f;
        public float successPauseSeconds = 1.6f;
        public float footprintInterval = 1f;

        [Header("Comfort and accessibility defaults")]
        public bool hapticsDefault = true;
        public bool generousDefault;
        public bool seatedDefault;
        public float seatedRaise = 0.45f;
        public float hapticAmplitude = 0.35f;

        [Header("Next topic")]
        public string nextTopicSceneName = "";
        public int randomSeed;

        public float PositionTolerance(bool generous) { return positionTolerance * (generous ? generousMultiplier : 1f); }
        public float TimeTolerance(bool generous) { return timeTolerance * (generous ? generousMultiplier : 1f); }
        public float AimSnap(bool generous) { return generous ? generousAimSnapDegrees : aimSnapDegrees; }
    }
}