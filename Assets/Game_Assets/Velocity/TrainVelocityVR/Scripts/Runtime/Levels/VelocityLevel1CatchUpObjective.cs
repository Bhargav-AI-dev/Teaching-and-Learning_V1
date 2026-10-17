using TMPro;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Level 1 race: both trains start side by side on the same line and run in the same direction at the speeds
    /// the learner sets. Each train stops at the FINISH line; when both have finished the learner answers
    /// "Which train is faster?". Same distance, less time = higher speed.
    /// </summary>
    public sealed class VelocityLevel1CatchUpObjective : VelocityLevelObjectiveBase
    {
        [SerializeField] VelocityRailPath referenceRail;
        [SerializeField] Transform checkpointZoneVisual;
        [SerializeField] Transform checkpointLine;

        float finish, finishTimeA = -1f, finishTimeB = -1f;

        public float FinishDistance => finish;
        public float FinishTimeA => finishTimeA;
        public float FinishTimeB => finishTimeB;
        public VelocityTrainId FasterTrain => finishTimeB >= 0f && (finishTimeA < 0f || finishTimeB < finishTimeA) ? VelocityTrainId.B : VelocityTrainId.A;
        public override VelocityObjectiveType ObjectiveType => VelocityObjectiveType.CatchUp;
        public override string ObjectiveText => "Set a speed for each train, press START, and observe which train reaches the finish line first.";
        public override bool HasQuestion => true;
        public override string QuestionPrompt => "Both trains started from the same line and travelled the same distance.\nWhich train has the greater speed?";
        public override int CorrectAnswer => FasterTrain == VelocityTrainId.A ? 0 : 1;

        protected override void OnInitialize()
        {
            finish = Variant.checkpointCentre;
            finishTimeA = finishTimeB = -1f;
            Checklist.Define(
                "Each train has a speed, and the speeds differ",
                "Race started",
                "Train A reached the finish line",
                "Train B reached the finish line",
                "Question answered");
            PlaceVisuals();
        }

        void PlaceVisuals()
        {
            if (referenceRail == null) return;
            Vector3 dir = referenceRail.PositiveDirection;
            Vector3 centre = referenceRail.EvaluatePosition(finish);
            if (checkpointZoneVisual != null)
            {
                Vector3 p = checkpointZoneVisual.position;
                p += dir * Vector3.Dot(centre - p, dir);
                checkpointZoneVisual.position = p;
                var s = checkpointZoneVisual.localScale;
                float parentScale = checkpointZoneVisual.parent != null ? checkpointZoneVisual.parent.lossyScale.x : 1f;
                s.x = 2f * Variant.checkpointHalfWidth * referenceRail.WorldUnitsPerMetre / Mathf.Max(1e-4f, parentScale);
                checkpointZoneVisual.localScale = s;
            }
            if (checkpointLine != null)
            {
                Vector3 p = checkpointLine.position;
                p += dir * Vector3.Dot(centre - p, dir);
                checkpointLine.position = p;
            }
        }

        public override bool CanStart(IVelocityTrainView a, IVelocityTrainView b, out string message)
        {
            message = null;
            if (a.TargetSpeed < 0.5f || b.TargetSpeed < 0.5f) { message = "Set a speed for both trains before starting the race."; return false; }
            if (Mathf.Abs(a.TargetSpeed - b.TargetSpeed) < 0.5f) { message = "The two speeds must be different before the race can start."; return false; }
            return true;
        }

        public override bool HasFinished(VelocityTrainId id) { return id == VelocityTrainId.A ? finishTimeA >= 0f : finishTimeB >= 0f; }

        protected override void OnRun() { Checklist.Set(0, true); Checklist.Set(1, true); }

        protected override void OnEvaluate(IVelocityTrainView a, IVelocityTrainView b, float t)
        {
            float thr = StopThreshold;
            if (a.DirectionSign < 0 && a.CurrentSpeed > thr) { Fail(VelocityFailureCause.WrongDirection, VelocityTrainId.A, "Train A moved west, away from the finish.", "Both trains must travel east, toward the finish line.", t); return; }
            if (b.DirectionSign < 0 && b.CurrentSpeed > thr) { Fail(VelocityFailureCause.WrongDirection, VelocityTrainId.B, "Train B moved west, away from the finish.", "Both trains must travel east, toward the finish line.", t); return; }
            if (finishTimeA < 0f && a.RailDistance + a.LengthMetres * 0.5f >= finish) { finishTimeA = t; Checklist.Set(2, true); }
            if (finishTimeB < 0f && b.RailDistance + b.LengthMetres * 0.5f >= finish) { finishTimeB = t; Checklist.Set(3, true); }
            if (finishTimeA >= 0f && finishTimeB >= 0f) Complete(Mathf.Min(finishTimeA, finishTimeB), Debrief());
        }

        string Debrief()
        {
            float distance = finish - Variant.startDistanceA;
            return "Distance " + distance.ToString("0") + " m:   Train A " + finishTimeA.ToString("0.0") + " s,   Train B " + finishTimeB.ToString("0.0") + " s.\n"
                + "Same distance, shorter time = greater speed.";
        }

        protected override string TimeoutMessage() { return "The time limit was reached before both trains finished."; }
        protected override string TimeoutHint() { return "Both trains need a speed to reach the finish line."; }

        public override string NextStep(IVelocityTrainView a, IVelocityTrainView b, VelocityTrainId selected, out int step, out int steps)
        {
            steps = 3;
            if (Status == VelocityObjectiveStatus.Running)
            {
                step = 2;
                if (finishTimeA >= 0f) return "Train A has finished. Observe Train B until it reaches the finish line.";
                if (finishTimeB >= 0f) return "Train B has finished. Observe Train A until it reaches the finish line.";
                return "The race is in progress. Observe which train reaches the finish line first.";
            }
            if (Status == VelocityObjectiveStatus.Succeeded) { step = 3; return "Answer the question on the panel."; }
            step = 1;
            if (a.TargetSpeed < 0.5f || b.TargetSpeed < 0.5f) return "Set a speed for each train using its + and - buttons.";
            if (Mathf.Abs(a.TargetSpeed - b.TargetSpeed) < 0.5f) return "The two speeds are equal. Adjust one of them so they differ.";
            return "Speeds are set. Press START to begin the race.";
        }

        public void WriteLiveStatus(TMP_Text target, IVelocityTrainView a, IVelocityTrainView b)
        {
            if (target == null) return;
            float leftA = Mathf.Max(0f, finish - (a.RailDistance + a.LengthMetres * 0.5f));
            float leftB = Mathf.Max(0f, finish - (b.RailDistance + b.LengthMetres * 0.5f));
            target.SetText("Distance to finish:  Train A {0:0} m   |   Train B {1:0} m", leftA, leftB);
        }
    }
}