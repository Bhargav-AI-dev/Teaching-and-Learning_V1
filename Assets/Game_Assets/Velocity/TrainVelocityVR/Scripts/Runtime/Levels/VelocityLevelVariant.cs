using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// One same-concept configuration of a level: start distances, directions, rails, goals, time limit, signals,
    /// zones and scenery. All distances are real metres along the measured rails.
    /// </summary>
    [CreateAssetMenu(menuName = "Velocity VR/Level Variant", fileName = "VelocityLevelVariant")]
    public sealed class VelocityLevelVariant : ScriptableObject
    {
        public string variantId = "L1-A";
        public string displayName = "Showcase";
        [TextArea] public string setupNote = "";
        [Range(0, 3)] public int difficulty = 1;

        [Header("Train A")]
        public int railIndexA;
        public float startDistanceA;
        public int directionA = 1;
        [Min(0f)] public float initialSpeedA;

        [Header("Train B")]
        public int railIndexB = 1;
        public float startDistanceB;
        public int directionB = 1;
        [Min(0f)] public float initialSpeedB;

        [Header("Shared")]
        [Tooltip("0 = use the tuning profile maximum.")]
        [Min(0f)] public float maximumSpeedOverride;
        public bool allowThrottleBeforeStart = true;
        [Tooltip("Race start: initial speeds are only preset as targets; at START both trains leave the line at their set speed.")]
        public bool raceStart;
        [Min(5f)] public float timeLimitSeconds = 90f;

        [Header("Level 1 - checkpoint")]
        public float checkpointCentre = 50f;
        [Min(0.5f)] public float checkpointHalfWidth = 8f;

        [Header("Level 2 - delivery")]
        public float stationStopA = 148f;
        public float stationStopB = 120f;
        public float crossingDistanceA = 112f;
        public float crossingDistanceB = 56f;
        [Min(0.5f)] public float crossingHalfWidth = 4f;
        [Min(0f)] public float orderedSpeedA = 6f;
        [Min(0f)] public float orderedSpeedB = 4f;
        [Tooltip("0 = no train, 1 = Train A, 2 = Train B")]
        [Range(0, 2)] public int initialSignalOwner = 1;
        [Min(0.5f)] public float brakingAllowance = 4f;

        [Header("Level 3 - head-on")]
        public float dangerCentre = 100f;
        [Min(1f)] public float dangerHalfWidth = 10f;

        [Header("Scenery")]
        [Min(0)] public int sceneryLayout;
    }
}