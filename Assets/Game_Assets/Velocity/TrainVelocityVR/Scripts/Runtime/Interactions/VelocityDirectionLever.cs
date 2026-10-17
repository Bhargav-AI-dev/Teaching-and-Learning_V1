using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Forward/reverse lever for one train. It unlocks (green lamp) only when the train's current and target speed
    /// are both at rest; a request while moving is refused with a snap-back, a message and a haptic pulse.
    /// </summary>
    public sealed class VelocityDirectionLever : VelocityLeverBase
    {
        [SerializeField] VelocityTrainId trainId;
        [SerializeField] VelocityTrainRegistry registry;

        int shownDirection;
        int shownLock = -1;

        public VelocityTrainId TrainId => trainId;
        public bool Unlocked { get; private set; }

        public void Configure(VelocityTrainId id, VelocityTrainRegistry trainRegistry, VelocityGameFlowController controller)
        {
            trainId = id; registry = trainRegistry; flow = controller;
        }

        public override void Press()
        {
            if (flow == null) return;
            if (!flow.RequestReverse(trainId)) PlaySnapBack();
        }

        public override void ResetLever()
        {
            base.ResetLever();
            shownDirection = 0;
            shownLock = -1;
        }

        protected override void RefreshState()
        {
            var train = registry != null ? registry.Get(trainId) : null;
            if (train == null) return;
            int dir = train.DirectionSign;
            if (dir != shownDirection)
            {
                shownDirection = dir;
                SetPosition(dir < 0);
                if (label != null && train.Rail != null)
                {
                    string compass = VelocityKinematics.CompassWord(train.Rail.PositiveDirection * dir).ToUpperInvariant();
                    label.text = trainId.Letter() + "  " + (dir > 0 ? "FORWARD" : "REVERSE") + "\n" + compass;
                }
            }
            Unlocked = train.Motor.CanReverse;
            int lockKey = Unlocked ? 1 : 0;
            if (lockKey != shownLock)
            {
                shownLock = lockKey;
                SetLamp(Unlocked ? new Color(0.2f, 1f, 0.35f) : new Color(1f, 0.15f, 0.1f));
            }
        }
    }
}