namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Physical constants for one run. <see cref="timeScale"/> k slows the whole run in time: g, rolling
    /// resistance and brake/drive limits scale with k^2 and set speeds with k, so the motion is the same path at k
    /// times the speed and every displayed value is the true value of the motion being shown.</summary>
    public struct NumMotionParameters
    {
        public float gravity;
        public float rollingResistance;
        public float dragCoefficient;
        public float controlledResponse;
        public float controlledMaxAcceleration;
        public float safetyMinimumSpeed;
        public float timeScale;
        public const float EmergencyDeceleration = 3f;
        /// <summary>Powered sections change speed by at most this much per second (comfort).</summary>
        public const float ControlledComfortAcceleration = 3f;

        public static NumMotionParameters From(NumPhysicsSettings s, NumLevelVariant v, float timeScale = 1f)
        {
            return new NumMotionParameters
            {
                gravity = s != null ? s.gravity : 9.81f,
                rollingResistance = v != null ? v.rollingResistance : (s != null ? s.rollingResistance : 0.118f),
                dragCoefficient = v != null ? v.dragCoefficient : (s != null ? s.dragCoefficient : 0.0015f),
                controlledResponse = s != null ? s.controlledResponse : 1.6f,
                controlledMaxAcceleration = s != null ? s.controlledMaxAcceleration : 3.5f,
                safetyMinimumSpeed = s != null ? s.safetyMinimumSpeed : 1.2f,
                timeScale = timeScale <= 0f ? 1f : timeScale
            };
        }
    }
}