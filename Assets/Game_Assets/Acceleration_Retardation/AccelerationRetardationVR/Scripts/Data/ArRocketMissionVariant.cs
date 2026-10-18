using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// One validated, same-concept setup of a mission. All thresholds, formulae, graph axes and presentation scales are
    /// derived from these numbers so a retry never changes the underlying physics concept.
    /// </summary>
    [CreateAssetMenu(menuName = "Teaching & Learning/Acceleration/Mission Variant", fileName = "ArVariant")]
    public sealed class ArRocketMissionVariant : ScriptableObject
    {
        [Header("Identity")]
        public string variantId = "1A";
        public int level = 1;
        public string variantLetter = "A";
        public ArMissionKind kind = ArMissionKind.Acceleration;
        [TextArea] public string summary = string.Empty;

        [Header("Kinematics (SI units)")]
        public double startSpeed;
        public double targetSpeed = 20.0;
        /// <summary>Level 1: deadline. Level 2: ramp duration. Level 3: braking-stage duration.</summary>
        public double durationSeconds = 5.0;
        public double targetAcceleration = 4.0;

        [Header("Free play (Levels 1 and 2)")]
        /// <summary>Rocket mass in kg. Shown on the card; it does not enter the simplified motion model.</summary>
        public double massKg = 5000.0;
        /// <summary>Target height above the launch pad in metres (Level 1: height at burn-out, Level 2: target altitude).</summary>
        public double targetHeight = 300.0;
        /// <summary>Level 2: the altitude where the rocket hovers before the climb.</summary>
        public double hoverAltitude = 240.0;
        /// <summary>Accepted height error at the end of the burn in metres.</summary>
        public double heightTolerance = 0.5;
        /// <summary>Console dial range and step (m/s).</summary>
        public int dialMin = 10;
        public int dialMax = 100;
        public int dialStep = 10;
        /// <summary>Level 2: the flight computer checks the climb at this fraction of the climb time.</summary>
        public double alertFraction = 0.5;
        [TextArea] public string formulaLine = string.Empty;

        [Header("Retired band fields (kept so old assets still load)")]
        public double bandMin = 3.0;
        public double bandMax = 5.0;
        public double overspeedThreshold = 25.0;
        public double minBandOccupancy = 0.8;
        /// <summary>Half-width of the accepted window around the target speed (Level 1: 19..21 for 20).</summary>
        public double speedTolerance = 1.0;

        [Header("Level 2 cruise")]
        public double cruiseHalfBand = 2.0;
        public double holdSeconds = 5.0;
        public double maxHoldWaitSeconds = 12.0;
        public double cruiseAccelerationTolerance = 0.5;
        public double averageAccelerationTolerance = 0.5;

        [Header("Level 3 landing")]
        public double gravityContribution = 1.0;
        public double reverseThrustMax = 7.0;
        public double qualificationMin = 4.0;
        public double qualificationMax = 6.0;
        public double finalApproachDistance = 12.0;
        public double finalApproachTimeLimit = 8.0;
        public double maxTouchdownSpeed = 2.0;
        public double maxPadOffset = 1.5;
        public double maxTiltDegrees = 8.0;
        public double startLateralOffset;
        /// <summary>Deterministic crosswind: constant lateral drift speed in m/s (0 = none).</summary>
        public double crosswindSpeed;

        [Header("Presentation")]
        /// <summary>Display compression: Unity units per simulated metre (HUD always shows true metres).</summary>
        public float metresToWorldUnits = 0.4f;
        public double graphMaxSpeed = 30.0;
        public double graphMaxTime = 6.0;
        public double graphMaxAxisStep = 5.0;
        [TextArea] public string announcement = string.Empty;

        /// <summary>Planned mission distance of the principal stage in metres (Level 1: 50, Level 2: 120, Level 3: 157.5).</summary>
        public double PlannedStageDistance { get { return (startSpeed + targetSpeed) * 0.5 * durationSeconds; } }

        /// <summary>Level 2 cruise distance at exactly the target speed over the hold time.</summary>
        public double PlannedCruiseDistance { get { return kind == ArMissionKind.Cruise ? targetSpeed * holdSeconds : 0.0; } }

        /// <summary>Total canonical distance (Level 2: ramp + cruise = 320 m).</summary>
        public double PlannedTotalDistance { get { return PlannedStageDistance + PlannedCruiseDistance; } }

        /// <summary>Level 3: starting height above the pad plane in metres (braking distance plus final approach).</summary>
        public double LandingStartDistance { get { return PlannedStageDistance + finalApproachDistance; } }

        public double RequiredAverageAcceleration { get { return durationSeconds > 0.0 ? (targetSpeed - startSpeed) / durationSeconds : 0.0; } }
    }
}
