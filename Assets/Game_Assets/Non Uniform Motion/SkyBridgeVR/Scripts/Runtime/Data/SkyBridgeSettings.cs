using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Tolerances, presentation timings, comfort defaults and the next-topic configuration.</summary>
    [CreateAssetMenu(menuName = "Sky Bridge/Settings", fileName = "SkyBridgeSettings")]
    public sealed class SkyBridgeSettings : ScriptableObject
    {
        [Header("Answers")]
        [Min(0f)] public float answerTolerance = 0.01f;
        [Range(3, 8)] public int maxEntryChars = 6;
        [Min(0.1f)] public float maxSpeed = 3f;

        [Header("Presentation (never part of motion time)")]
        [Tooltip("Seconds between one wooden plank and the next while a link builds.")]
        [Min(0.005f)] public float plankInterval = 0.045f;
        [Tooltip("Seconds a plank takes to drop into place.")]
        [Min(0.02f)] public float plankDropSeconds = 0.16f;
        [Tooltip("Upper limit for laying all planks of one link (long spans lay planks faster).")]
        [Min(0.2f)] public float maxBuildSeconds = 1.3f;
        [Tooltip("Pause before an automatic crossing starts.")]
        [Min(0f)] public float autoCrossDelay = 0.5f;
        [Min(0.1f)] public float intervalStripSeconds = 1.2f;
        [Tooltip("The crack before the bridge gives way.")]
        [Min(0.05f)] public float crackSeconds = 0.4f;
        [Tooltip("How long the player free-falls before fading into the clouds.")]
        [Min(0.5f)] public float freeFallSeconds = 2.4f;
        [Min(1f)] public float maxFallSpeed = 22f;
        [Min(0.05f)] public float fadeSeconds = 0.45f;

        [Header("Comfort")]
        public SkyBridgeComfortMode comfortMode = SkyBridgeComfortMode.GuidedCrossing;
        [Tooltip("Free fall on a collapse (the player drops with the planks). Off = the bridge falls away and the view fades.")]
        public bool fallEffect = true;
        public bool haptics = true;
        [Range(0f, 1f)] public float vignetteStrength = 0.55f;
        [Tooltip("Head distance from the route body (m) before the crossing pauses with a warning.")]
        [Min(0.2f)] public float safeRadius = 0.9f;
        [Tooltip("Eye height (m) used in desktop mode.")]
        public float eyeHeight = 1.6f;

        [Header("Routing")]
        [Tooltip("Scene loaded after a 3/3 final check, if it is in Build Settings. Empty = stay on the completion panel.")]
        public string nextSceneName = "Velocity";
        public string nextTopicLabel = "Velocity";
    }
}
