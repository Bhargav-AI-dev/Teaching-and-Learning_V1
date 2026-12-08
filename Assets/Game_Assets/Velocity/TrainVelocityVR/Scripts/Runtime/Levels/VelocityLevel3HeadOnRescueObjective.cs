using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Level 3: opposite directions. The trains start at opposite ends of one track and travel toward each other
    /// at the speeds the learner sets. After START the learner must stop both trains (BRAKE, or - on each train)
    /// before either enters the red danger zone in the middle. The gap closes at speed A + speed B.
    /// </summary>
    public sealed class VelocityLevel3HeadOnRescueObjective : VelocityLevelObjectiveBase
    {
        /// <summary>Each train must have moved this far before a stop counts (so it cannot be stopped on the spot).</summary>
        public const float MinimumRunMetres = 8f;

        [SerializeField] VelocityDangerZoneController dangerZone;
        [SerializeField] VelocityRailPath rail;
        [SerializeField] Transform homeMarkerA;
        [SerializeField] Transform homeMarkerB;
        [SerializeField] Transform homePlatformA;
        [SerializeField] Transform homePlatformB;
        [SerializeField] VelocityBrakingDistanceVisualizer brakingA;
        [SerializeField] VelocityBrakingDistanceVisualizer brakingB;

        float zoneStart, zoneEnd, startSpeedA, startSpeedB, minimumGap = float.PositiveInfinity;

        public float ZoneStart => zoneStart;
        public float ZoneEnd => zoneEnd;
        public float MinimumGap => minimumGap;
        public override VelocityObjectiveType ObjectiveType => VelocityObjectiveType.HeadOnRescue;
        public override string ObjectiveText => "The trains travel toward each other. Start them, then stop both before the red danger zone.";

        public void ConfigureForTests(VelocityDangerZoneController controller) { dangerZone = controller; }

        protected override void OnInitialize()
        {
            float freeze = Tuning != null ? Tuning.collisionFreezeGap : 2f;
            zoneStart = Variant.dangerCentre - Variant.dangerHalfWidth;
            zoneEnd = Variant.dangerCentre + Variant.dangerHalfWidth;
            if (dangerZone != null) dangerZone.Configure(Variant.dangerCentre, Variant.dangerHalfWidth, freeze);
            minimumGap = float.PositiveInfinity;
            startSpeedA = startSpeedB = 0f;
            Checklist.Define(
                "Each train has a speed",
                "Race started - the trains approach each other",
                "Train A stopped before the danger zone",
                "Train B stopped before the danger zone");
            Place(homeMarkerA, Variant.startDistanceA);
            Place(homeMarkerB, Variant.startDistanceB);
            Place(homePlatformA, Variant.startDistanceA);
            Place(homePlatformB, Variant.startDistanceB);
            if (brakingA != null) { brakingA.SetActive(true); brakingA.SetHazard(zoneStart); }
            if (brakingB != null) { brakingB.SetActive(true); brakingB.SetHazard(zoneEnd); }
        }

        void Place(Transform t, float distance)
        {
            if (t == null || rail == null) return;
            Vector3 dir = rail.PositiveDirection;
            Vector3 target = rail.EvaluatePosition(distance);
            Vector3 p = t.position;
            p += dir * Vector3.Dot(target - p, dir);
            t.position = p;
        }

        public override bool CanStart(IVelocityTrainView a, IVelocityTrainView b, out string message)
        {
            message = null;
            if (a.TargetSpeed < 0.5f || b.TargetSpeed < 0.5f) { message = "Set a speed for both trains before starting."; return false; }
            return true;
        }

        protected override void OnRun() { Checklist.Set(0, true); Checklist.Set(1, true); }

        static bool Ran(IVelocityTrainView t) { return t.DistanceTravelled >= MinimumRunMetres; }

        protected override void OnEvaluate(IVelocityTrainView a, IVelocityTrainView b, float t)
        {
            if (startSpeedA <= 0f) startSpeedA = a.CurrentSpeed;
            if (startSpeedB <= 0f) startSpeedB = b.CurrentSpeed;
            float aEast = a.RailDistance + a.LengthMetres * 0.5f;
            float bWest = b.RailDistance - b.LengthMetres * 0.5f;
            minimumGap = Mathf.Min(minimumGap, bWest - aEast);

            VelocityDangerResult danger;
            if (dangerZone != null)
                danger = dangerZone.Observe(a, b, brakingA != null ? brakingA.BrakingDistanceMetres : 0f, brakingB != null ? brakingB.BrakingDistanceMetres : 0f);
            else
            {
                float freeze = Tuning != null ? Tuning.collisionFreezeGap : 2f;
                danger = bWest - aEast <= freeze ? VelocityDangerResult.CollisionImminent : aEast >= zoneStart ? VelocityDangerResult.AEntered : bWest <= zoneEnd ? VelocityDangerResult.BEntered : VelocityDangerResult.Safe;
            }
            if (danger == VelocityDangerResult.CollisionImminent)
            {
                Fail(VelocityFailureCause.Collision, VelocityTrainId.A, "The trains were about to collide and were frozen just in time.",
                    "Opposite directions: the gap closes at speed A + speed B, so it shrinks very quickly. Brake earlier.", t);
                return;
            }
            if (danger == VelocityDangerResult.AEntered || danger == VelocityDangerResult.BEntered)
            {
                var id = danger == VelocityDangerResult.AEntered ? VelocityTrainId.A : VelocityTrainId.B;
                Fail(VelocityFailureCause.DangerZone, id, id.DisplayName() + " entered the red danger zone.",
                    "Watch each train's braking-distance strip and press BRAKE before the strip reaches the red zone.", t);
                return;
            }
            bool okA = Ran(a) && a.IsStopped, okB = Ran(b) && b.IsStopped;
            Checklist.Set(2, okA);
            Checklist.Set(3, okB);
            if (okA && okB) Complete(t, Debrief(a, b));
        }

        string Debrief(IVelocityTrainView a, IVelocityTrainView b)
        {
            float closing = startSpeedA + startSpeedB;
            return "Train A " + startSpeedA.ToString("0") + " m/s EAST,  Train B " + startSpeedB.ToString("0") + " m/s WEST.\n"
                + "Opposite directions: the gap closed at " + startSpeedA.ToString("0") + " + " + startSpeedB.ToString("0") + " = " + closing.ToString("0") + " m/s.";
        }

        protected override string TimeoutMessage() { return "The time limit was reached before both trains were stopped."; }
        protected override string TimeoutHint() { return "Start the trains, then press BRAKE to stop both before the danger zone."; }

        public override string NextStep(IVelocityTrainView a, IVelocityTrainView b, VelocityTrainId selected, out int step, out int steps)
        {
            steps = 3;
            if (Status == VelocityObjectiveStatus.Running)
            {
                step = 2;
                if (!Ran(a) || !Ran(b)) return "The trains are approaching each other. Get ready to brake.";
                return "Stop both trains before the red zone: press BRAKE, or - on each train.";
            }
            if (Status == VelocityObjectiveStatus.Succeeded) { step = 3; return "Both trains stopped safely."; }
            step = 1;
            if (a.TargetSpeed < 0.5f || b.TargetSpeed < 0.5f) return "Set a speed for each train. Train A travels east, Train B travels west. Then press START.";
            return "Speeds are set. Press START, then stop both trains before the red danger zone.";
        }

        public void WriteLiveStatus(TMP_Text target, IVelocityTrainView a, IVelocityTrainView b, VelocityTrainId selected)
        {
            if (target == null) return;
            float gap = (b.RailDistance - b.LengthMetres * 0.5f) - (a.RailDistance + a.LengthMetres * 0.5f);
            float closing = VelocityKinematics.ClosingSpeed(a.RailDistance, a.SignedVelocity, b.RailDistance, b.SignedVelocity);
            target.SetText("Gap {0:0} m   |   closing at {1:0} m/s", gap, closing);
        }
    }
}