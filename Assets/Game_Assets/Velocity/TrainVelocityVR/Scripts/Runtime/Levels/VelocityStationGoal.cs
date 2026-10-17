using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// A platform stop mark: correct arrival (stopped within tolerance), overrun beyond the braking allowance, the
    /// station approach zone and the gate sequence (gate only after a valid stopped arrival).
    /// </summary>
    public sealed class VelocityStationGoal
    {
        public float StopDistance { get; private set; }
        public float Tolerance { get; private set; }
        public float OverrunAllowance { get; private set; }
        public int ApproachSign { get; private set; } = 1;
        public float ApproachLength { get; private set; } = 20f;
        public bool GateOpened { get; private set; }
        public bool Arrived { get; private set; }

        public void Configure(float stopDistance, float tolerance, float overrunAllowance, int approachSign, float approachLength = 20f)
        {
            StopDistance = stopDistance;
            Tolerance = tolerance;
            OverrunAllowance = overrunAllowance;
            ApproachSign = VelocityKinematics.NormalizeSign(approachSign);
            ApproachLength = approachLength;
            Reset();
        }

        public void Reset() { GateOpened = false; Arrived = false; }

        /// <summary>Positive while the train is still before the mark in its approach direction.</summary>
        public float DistanceToMark(IVelocityTrainView t) { return (StopDistance - t.RailDistance) * ApproachSign; }

        public bool IsStoppedAtMark(IVelocityTrainView t)
        {
            return Mathf.Abs(t.RailDistance - StopDistance) <= Tolerance + 1e-4f && t.IsStopped;
        }

        public bool HasOverrun(IVelocityTrainView t) { return -DistanceToMark(t) > OverrunAllowance; }

        public bool IsInsideStationZone(IVelocityTrainView t)
        {
            float before = DistanceToMark(t);
            return before <= ApproachLength && before >= -OverrunAllowance;
        }

        /// <summary>Records a valid arrival. Returns true the first time.</summary>
        public bool MarkArrived(IVelocityTrainView t)
        {
            if (Arrived || !IsStoppedAtMark(t)) return false;
            Arrived = true;
            return true;
        }

        public bool TryOpenGate(IVelocityTrainView t)
        {
            if (GateOpened || !IsStoppedAtMark(t)) return false;
            Arrived = true;
            GateOpened = true;
            return true;
        }
    }
}