using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Selects Train A or B through the ray, a touch or a desktop click (on the train or its console card).</summary>
    public sealed class VelocityTrainSelectionInteractor : VelocityPointerTarget
    {
        [SerializeField] VelocityTrainId trainId;
        [SerializeField] VelocityGameFlowController flow;

        public VelocityTrainId TrainId => trainId;

        public void Configure(VelocityTrainId id, VelocityGameFlowController controller) { trainId = id; flow = controller; }

        public override void Press()
        {
            if (flow != null) flow.RequestSelect(trainId);
        }
    }
}