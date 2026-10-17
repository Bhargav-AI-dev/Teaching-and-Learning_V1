namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Everything the motion model needs about the track at the cart's position for one step.</summary>
    public struct NumStepInput
    {
        /// <summary>Y component of the unit path tangent (positive = uphill).</summary>
        public float tangentY;
        /// <summary>Speed-controlled (lift / transfer / return) section.</summary>
        public bool controlled;
        public float controlledSpeed;
        /// <summary>Speed-change limit of the powered section, m/s^2 (0 = default comfort limit).</summary>
        public float controlledAcceleration;
        /// <summary>Constant brake deceleration of a labelled brake section, m/s^2 (0 = none).</summary>
        public float brakeDeceleration;
        /// <summary>Assessed sections never receive the safety minimum speed.</summary>
        public bool assessed;
        /// <summary>Metres left to a labelled hold-brake stop point, or negative when no stop is planned here.</summary>
        public float stopRemaining;
        /// <summary>Emergency stop: ease to zero.</summary>
        public bool emergency;
    }
}