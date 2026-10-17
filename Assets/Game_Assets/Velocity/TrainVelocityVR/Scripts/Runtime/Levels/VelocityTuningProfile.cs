using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Shared speed, acceleration, tolerance, replay and comfort values (real metres and seconds).</summary>
    [CreateAssetMenu(menuName = "Velocity VR/Tuning Profile", fileName = "VelocityTuningProfile")]
    public sealed class VelocityTuningProfile : ScriptableObject
    {
        [Header("Speed and acceleration (m/s, m/s^2)")]
        [Min(0.1f)] public float maximumSpeed = 8f;
        [Min(0.1f)] public float throttleAdjustRate = 3f;
        [Min(0.1f)] public float acceleration = 2f;
        [Min(0.1f)] public float braking = 3f;
        [Min(0.1f)] public float emergencyBraking = 8f;
        [Min(0f)] public float stopThreshold = 0.05f;

        [Header("Tolerances")]
        [Min(0f)] public float stationStopTolerance = 0.35f;
        [Min(0f)] public float catchUpTolerance = 1f;
        [Min(0f)] public float checkpointTimeTolerance = 2f;
        [Tooltip("Gap (m) at which two trains on one rail are frozen before visual contact.")]
        [Min(0f)] public float collisionFreezeGap = 2f;
        [Range(0f, 0.9f)] public float throttleDeadZone = 0.2f;
        [Min(0f)] public float orderSpeedTolerance = 0.5f;
        [Min(0f)] public float orderHoldSeconds = 2f;
        [Min(0f)] public float unresolvedReversalSeconds = 8f;

        [Header("Presentation")]
        [Min(0.01f)] public float worldUnitsPerMetre = 0.25f;
        [Min(1f)] public float trainLengthMetres = 23.8f;

        [Header("Replay")]
        [Min(0.02f)] public float replaySampleInterval = 0.1f;
        [Min(10f)] public float replayMaxSeconds = 300f;
        [Min(0.25f)] public float replayPlaybackSpeed = 1.5f;
        [Min(0f)] public float successReplayLeadIn = 5f;

        [Header("Comfort")]
        public bool hapticsEnabled = true;
        [Range(0f, 1f)] public float hapticAmplitude = 0.35f;
        [Min(0f)] public float variantTransitionSeconds = 1.5f;

        public VelocityMotorSettings MotorSettings =>
            new VelocityMotorSettings(maximumSpeed, throttleAdjustRate, acceleration, braking, emergencyBraking, stopThreshold);
    }
}