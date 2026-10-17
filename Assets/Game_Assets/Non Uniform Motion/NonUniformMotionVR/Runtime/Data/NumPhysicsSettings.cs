using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Global physics and classification constants. 1 Unity unit = 1 metre.</summary>
    [CreateAssetMenu(menuName = "Teaching & Learning/Non-Uniform Motion/Physics Settings", fileName = "NUM_PhysicsSettings")]
    public sealed class NumPhysicsSettings : ScriptableObject
    {
        [Header("Simulation")]
        [Tooltip("Magnitude of g used for gravity along the track, m/s^2 (Physics.gravity direction is -Y).")]
        public float gravity = 9.81f;
        [Tooltip("Fixed educational time step, s. 0.1 s sampling must be a whole number of steps.")]
        public float fixedStep = 0.02f;
        [Tooltip("Recorder sampling rate, Hz.")]
        public int sampleRateHz = 10;
        [Tooltip("Default rolling resistance, m/s^2 (opposes forward motion).")]
        public float rollingResistance = 0.118f;
        [Tooltip("Default quadratic drag coefficient k in a = k v^2, 1/m.")]
        public float dragCoefficient = 0.0015f;
        [Tooltip("Speed-controlled sections reach their set speed with this response, 1/s.")]
        public float controlledResponse = 1.6f;
        [Tooltip("Maximum acceleration a lift/transfer drive may add or remove, m/s^2.")]
        public float controlledMaxAcceleration = 15f;
        [Tooltip("Outside assessed sections only: a stalled cart is kept moving at this speed, m/s (never shown as physics).")]
        public float safetyMinimumSpeed = 1.2f;

        [Header("Classification (NumVelocityAnalyzer)")]
        [Tooltip("Speed change below this over an interval counts as approximately constant, m/s.")]
        public float speedTolerance = 0.6f;
        [Tooltip("Turning faster than this counts as a direction change, degrees per second.")]
        public float directionRateTolerance = 6f;
        [Tooltip("Minimum interval duration before a classification may change, s.")]
        public float minimumInterval = 0.8f;

        [Header("Comfort")]
        public float maxBankDegrees = 22f;
        public float maxComfortAcceleration = 12f;

        public int StepsPerSample => Mathf.Max(1, Mathf.RoundToInt(1f / (sampleRateHz * fixedStep)));
        public float SampleInterval => StepsPerSample * fixedStep;

        void OnValidate()
        {
            gravity = Mathf.Max(0.1f, gravity);
            fixedStep = Mathf.Clamp(fixedStep, 0.001f, 0.05f);
            sampleRateHz = Mathf.Clamp(sampleRateHz, 1, 60);
            rollingResistance = Mathf.Max(0f, rollingResistance);
            dragCoefficient = Mathf.Max(0f, dragCoefficient);
            speedTolerance = Mathf.Max(0.01f, speedTolerance);
            minimumInterval = Mathf.Max(0.1f, minimumInterval);
        }
    }
}