namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Single unambiguous outcome of a mission attempt.</summary>
    public enum ArMissionOutcome
    {
        None = 0,
        Success = 1,
        /// <summary>Retired (the old Level 1 overspeed rule).</summary>
        Overspeed = 2,
        SpeedBelowTarget = 3,
        SpeedAboveTarget = 4,
        AccelerationBandMissed = 5,
        CruiseTimeout = 6,
        /// <summary>Level 3: braked too late, reached the pad too fast during the braking stage.</summary>
        BrakedTooLate = 7,
        /// <summary>Level 3: stopped above the pad and ran out of time.</summary>
        StoppedAbovePad = 8,
        /// <summary>Level 3: contact speed above the touchdown limit.</summary>
        HardImpact = 9,
        /// <summary>Level 3: contact point further from the pad centre than the limit.</summary>
        OffPad = 10,
        /// <summary>Level 3: tilt at contact above the limit.</summary>
        TiltExceeded = 11,
        /// <summary>Level 3: final approach timed out in the air.</summary>
        Timeout = 12,
        /// <summary>Level 1: the chosen launch velocity was too low, the rocket was below the target height at burn-out.</summary>
        FellShort = 13,
        /// <summary>Level 1: the chosen launch velocity was too high, the rocket was above the target height at burn-out.</summary>
        Overshot = 14,
        /// <summary>Level 2: the alert countdown ran out before the speed was fixed.</summary>
        AlertTimeout = 15,
        /// <summary>Level 2: the rescue question saved the attempt.</summary>
        Rescued = 16
    }
}