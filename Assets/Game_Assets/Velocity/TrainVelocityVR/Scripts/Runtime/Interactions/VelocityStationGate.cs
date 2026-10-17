using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Level 2 station gate control. The flow asks the objective; the gate opens only after a valid stopped arrival.
    /// The platform barrier in the world animates with it.
    /// </summary>
    public sealed class VelocityStationGate : VelocityLeverBase
    {
        [SerializeField] VelocityTrainId trainId;
        [SerializeField] Transform barrier;
        [SerializeField] float barrierOpenAngle = 80f;

        bool open;
        float barrierAngle;

        public VelocityTrainId TrainId => trainId;
        public bool IsOpen => open;

        public void Configure(VelocityTrainId id, Transform worldBarrier, VelocityGameFlowController controller)
        {
            trainId = id; barrier = worldBarrier; flow = controller;
        }

        public override void Press()
        {
            if (flow == null) return;
            var result = flow.RequestGate(trainId);
            if (result == VelocityGateResult.Opened || result == VelocityGateResult.AlreadyOpen) { open = true; SetPosition(true); }
            else PlaySnapBack();
        }

        /// <summary>Gates are automatic: the flow calls this when the train stopped on its mark.</summary>
        public void ShowOpen() { open = true; SetPosition(true); barrierAngle = barrierOpenAngle; ApplyBarrier(); }

        public override void ResetLever()
        {
            base.ResetLever();
            open = false;
            barrierAngle = 0f;
            ApplyBarrier();
        }

        protected override void RefreshState()
        {
            SetLamp(open ? new Color(0.2f, 1f, 0.35f) : new Color(1f, 0.55f, 0.1f));
            float goal = open ? barrierOpenAngle : 0f;
            if (!Mathf.Approximately(barrierAngle, goal))
            {
                barrierAngle = Mathf.MoveTowards(barrierAngle, goal, 120f * Time.unscaledDeltaTime);
                ApplyBarrier();
            }
        }

        void ApplyBarrier()
        {
            if (barrier != null) barrier.localRotation = Quaternion.Euler(0f, 0f, barrierAngle);
        }
    }
}