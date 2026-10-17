using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Activates exactly one level root, applies a variant, re-uses the two train controllers on the new rails and
    /// resets every level-local thing: objective, signals, gates, levers, zones and alerts.
    /// </summary>
    public sealed class VelocityLevelManager : MonoBehaviour
    {
        [SerializeField] VelocityLevelRoot[] levelRoots = new VelocityLevelRoot[3];
        [SerializeField] VelocityTrainRegistry registry;
        [SerializeField] VelocityTuningProfile tuning;
        [SerializeField] VelocityTrainTelemetry telemetry;
        [SerializeField] VelocityBrakingDistanceVisualizer[] brakingVisualizers = new VelocityBrakingDistanceVisualizer[0];
        [SerializeField] VelocityLeverBase[] directionLevers = new VelocityLeverBase[0];
        [SerializeField] VelocityLeverBase startLever;
        [SerializeField] VelocityLeverBase crossingLever;
        [SerializeField] VelocityLeverBase[] gateControls = new VelocityLeverBase[0];
        [SerializeField] VelocityLeverBase emergencyLever;

        int activeLevel = -1;
        int activeVariantIndex = -1;
        VelocityLevelVariant activeVariant;

        public int LevelCount => levelRoots.Length;
        public int ActiveLevelIndex => activeLevel;
        public int ActiveVariantIndex => activeVariantIndex;
        public VelocityLevelVariant ActiveVariant => activeVariant;
        public VelocityLevelRoot ActiveRoot => activeLevel >= 0 ? levelRoots[activeLevel] : null;
        public VelocityLevelObjectiveBase ActiveObjective => ActiveRoot != null ? ActiveRoot.Objective : null;
        public VelocityLevelDefinition ActiveDefinition => ActiveRoot != null ? ActiveRoot.Definition : null;
        public VelocityLevelRoot Root(int level) { return levelRoots[Mathf.Clamp(level, 0, levelRoots.Length - 1)]; }
        public VelocityLevelDefinition Definition(int level) { return Root(level) != null ? Root(level).Definition : null; }

        public void ActivateLevel(int level, int variantIndex)
        {
            level = Mathf.Clamp(level, 0, levelRoots.Length - 1);
            for (int i = 0; i < levelRoots.Length; i++)
                if (levelRoots[i] != null) levelRoots[i].gameObject.SetActive(i == level);

            var root = levelRoots[level];
            var definition = root.Definition;
            var variant = definition.Variant(variantIndex);
            activeLevel = level;
            activeVariantIndex = variantIndex;
            activeVariant = variant;

            root.SetSceneryLayout(variant.sceneryLayout);

            for (int i = 0; i < brakingVisualizers.Length; i++)
                if (brakingVisualizers[i] != null) { brakingVisualizers[i].ClearHazard(); brakingVisualizers[i].SetActive(false); }

            var a = registry.TrainA;
            var b = registry.TrainB;
            a.PlaceOnRail(root.Rail(variant.railIndexA), variant.railIndexA, variant.startDistanceA, variant.directionA, variant.initialSpeedA, variant.maximumSpeedOverride);
            b.PlaceOnRail(root.Rail(variant.railIndexB), variant.railIndexB, variant.startDistanceB, variant.directionB, variant.initialSpeedB, variant.maximumSpeedOverride);
            if (variant.raceStart)
            {
                a.PlaceOnRail(root.Rail(variant.railIndexA), variant.railIndexA, variant.startDistanceA, variant.directionA, 0f, variant.maximumSpeedOverride);
                b.PlaceOnRail(root.Rail(variant.railIndexB), variant.railIndexB, variant.startDistanceB, variant.directionB, 0f, variant.maximumSpeedOverride);
                a.SetTargetSpeed(variant.initialSpeedA);
                b.SetTargetSpeed(variant.initialSpeedB);
            }
            a.SetHeld(false);
            b.SetHeld(false);
            a.SetMotionEnabled(false);
            b.SetMotionEnabled(false);
            a.SetThrottleEnabled(false);
            b.SetThrottleEnabled(false);
            if (a.Visuals != null) a.Visuals.SetAlert(false);
            if (b.Visuals != null) b.Visuals.SetAlert(false);
            registry.SetVisible(true);
            registry.Select(VelocityTrainId.A);
            if (telemetry != null) telemetry.ResetAttempt();

            if (root.Objective != null) root.Objective.Initialize(level, variant, tuning);
            ConfigureInteractions(definition.allowedControls);
        }

        public void ConfigureInteractions(VelocityControlFlags flags)
        {
            bool dir = (flags & VelocityControlFlags.DirectionLevers) != 0;
            for (int i = 0; i < directionLevers.Length; i++) Setup(directionLevers[i], dir);
            Setup(startLever, (flags & VelocityControlFlags.StartSignal) != 0);
            Setup(crossingLever, (flags & VelocityControlFlags.CrossingSignal) != 0);
            for (int i = 0; i < gateControls.Length; i++) Setup(gateControls[i], (flags & VelocityControlFlags.StationGates) != 0);
            Setup(emergencyLever, (flags & VelocityControlFlags.EmergencyBrake) != 0);
        }

        static void Setup(VelocityLeverBase lever, bool used)
        {
            if (lever == null) return;
            lever.gameObject.SetActive(used);
            if (used) lever.ResetLever();
        }

        public void DeactivateAll()
        {
            for (int i = 0; i < levelRoots.Length; i++) if (levelRoots[i] != null) levelRoots[i].gameObject.SetActive(false);
            activeLevel = -1;
        }
    }
}