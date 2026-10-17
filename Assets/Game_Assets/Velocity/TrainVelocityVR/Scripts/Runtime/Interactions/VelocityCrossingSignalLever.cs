using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Level 2 crossing permission: left = green for Train A, right = green for Train B.</summary>
    public sealed class VelocityCrossingSignalLever : VelocityLeverBase
    {
        [SerializeField] VelocityCrossingOccupancyController crossing;

        VelocityCrossingOwner shown = (VelocityCrossingOwner)(-1);

        public void Configure(VelocityCrossingOccupancyController controller, VelocityGameFlowController flowController)
        {
            crossing = controller; flow = flowController;
        }

        public override void Press()
        {
            if (flow == null || !flow.RequestCrossingToggle()) PlaySnapBack();
        }

        public override void ResetLever()
        {
            base.ResetLever();
            shown = (VelocityCrossingOwner)(-1);
        }

        protected override void RefreshState()
        {
            if (crossing == null) return;
            var owner = crossing.Owner;
            if (owner == shown) return;
            shown = owner;
            SetPosition(owner == VelocityCrossingOwner.B);
            SetLamp(owner == VelocityCrossingOwner.A ? new Color(0.2f, 0.6f, 1f) : owner == VelocityCrossingOwner.B ? new Color(1f, 0.35f, 0.2f) : new Color(1f, 0.1f, 0.1f));
            if (label != null) label.text = owner == VelocityCrossingOwner.A ? "CROSSING\nGREEN: A" : owner == VelocityCrossingOwner.B ? "CROSSING\nGREEN: B" : "CROSSING\nRED";
        }
    }
}