using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Level 2: different directions. Train A runs east and Train B runs north toward one shared crossing.
    /// The learner sets both speeds and presses START. There is no signal: the trains must simply never be inside
    /// the crossing at the same time. Success = both trains have passed through the crossing.
    /// </summary>
    public sealed class VelocityLevel2DirectionDeliveryObjective : VelocityLevelObjectiveBase
    {
        [SerializeField] VelocityCrossingOccupancyController crossing;
        [SerializeField] VelocityRailPath railA;
        [SerializeField] VelocityRailPath railB;
        [SerializeField] Transform stopMarkerA;
        [SerializeField] Transform stopMarkerB;
        [SerializeField] Transform platformA;
        [SerializeField] Transform platformB;

        float passTimeA = -1f, passTimeB = -1f;
        bool endA, endB;

        public VelocityCrossingOccupancyController Crossing => crossing;
        public float PassTimeA => passTimeA;
        public float PassTimeB => passTimeB;
        public override VelocityObjectiveType ObjectiveType => VelocityObjectiveType.DirectionDelivery;
        public override string ObjectiveText => "Train A travels east and Train B travels north. Set their speeds so they never meet at the crossing.";

        public void ConfigureForTests(VelocityCrossingOccupancyController crossingController) { crossing = crossingController; }

        protected override void OnInitialize()
        {
            if (crossing != null) crossing.ConfigureUnsignalled(Variant.crossingDistanceA, Variant.crossingDistanceB, Variant.crossingHalfWidth);
            passTimeA = passTimeB = -1f;
            endA = endB = false;
            Checklist.Define(
                "Each train has a speed",
                "Race started",
                "Train A passed the crossing",
                "Train B passed the crossing",
                "No collision at the crossing");
            // The stations of the earlier delivery version are not used in this level.
            foreach (var t in new[] { stopMarkerA, stopMarkerB, platformA, platformB }) if (t != null) t.gameObject.SetActive(false);
        }

        public override bool HasFinished(VelocityTrainId id) { return id == VelocityTrainId.A ? endA : endB; }

        public override bool CanStart(IVelocityTrainView a, IVelocityTrainView b, out string message)
        {
            message = null;
            if (a.TargetSpeed < 0.5f || b.TargetSpeed < 0.5f) { message = "Set a speed for both trains before starting."; return false; }
            return true;
        }

        protected override void OnRun() { Checklist.Set(0, true); Checklist.Set(1, true); }

        protected override void OnEvaluate(IVelocityTrainView a, IVelocityTrainView b, float t)
        {
            // A train that reaches the end of its line waits there.
            if (!endA && railA != null && a.RailDistance + a.LengthMetres * 0.5f >= railA.MaximumDistance - 2f) endA = true;
            if (!endB && railB != null && b.RailDistance + b.LengthMetres * 0.5f >= railB.MaximumDistance - 2f) endB = true;
            if (crossing == null) return;
            var result = crossing.Observe(a, b);
            if (result == VelocityCrossingResult.Conflict)
            {
                Checklist.Set(4, VelocityChecklistState.Failed);
                Fail(VelocityFailureCause.CrossingConflict, VelocityTrainId.B, "Both trains reached the crossing at the same time.",
                    "The trains move in different directions toward one point. Give them clearly different speeds, or slow one train down so the other passes first.", t);
                return;
            }
            if (passTimeA < 0f && crossing.PassesA > 0) { passTimeA = t; Checklist.Set(2, true); }
            if (passTimeB < 0f && crossing.PassesB > 0) { passTimeB = t; Checklist.Set(3, true); }
            if (passTimeA >= 0f && passTimeB >= 0f)
            {
                Checklist.Set(4, true);
                Complete(Mathf.Max(passTimeA, passTimeB), Debrief(a, b));
            }
        }

        string Debrief(IVelocityTrainView a, IVelocityTrainView b)
        {
            var first = passTimeA <= passTimeB ? "Train A" : "Train B";
            return "Train A: " + a.CurrentSpeed.ToString("0") + " m/s EAST.   Train B: " + b.CurrentSpeed.ToString("0") + " m/s NORTH.\n"
                + first + " cleared the crossing first, so the paths never met at the same time.";
        }

        protected override string TimeoutMessage() { return "The time limit was reached before both trains passed the crossing."; }
        protected override string TimeoutHint() { return "Both trains need a speed to pass the crossing."; }

        public override string NextStep(IVelocityTrainView a, IVelocityTrainView b, VelocityTrainId selected, out int step, out int steps)
        {
            steps = 3;
            if (Status == VelocityObjectiveStatus.Running)
            {
                step = 2;
                if (passTimeA >= 0f) return "Train A has passed the crossing. Train B can now pass safely.";
                if (passTimeB >= 0f) return "Train B has passed the crossing. Train A can now pass safely.";
                return "Watch the crossing. If both trains will arrive together, slow one of them down.";
            }
            if (Status == VelocityObjectiveStatus.Succeeded) { step = 3; return "Both trains passed the crossing safely."; }
            step = 1;
            if (a.TargetSpeed < 0.5f || b.TargetSpeed < 0.5f) return "Set a speed for each train. Train A travels east, Train B travels north. Then press START.";
            return "Speeds are set. Press START. The trains must not be in the crossing at the same time.";
        }

        public void WriteLiveStatus(TMP_Text target, IVelocityTrainView a, IVelocityTrainView b, VelocityTrainId selected)
        {
            if (target == null) return;
            float da = Mathf.Max(0f, (Variant.crossingDistanceA - Variant.crossingHalfWidth) - (a.RailDistance + a.LengthMetres * 0.5f));
            float db = Mathf.Max(0f, (Variant.crossingDistanceB - Variant.crossingHalfWidth) - (b.RailDistance + b.LengthMetres * 0.5f));
            target.SetText("Distance to crossing:  Train A {0:0} m   |   Train B {1:0} m", passTimeA >= 0f ? 0f : da, passTimeB >= 0f ? 0f : db);
        }
    }
}