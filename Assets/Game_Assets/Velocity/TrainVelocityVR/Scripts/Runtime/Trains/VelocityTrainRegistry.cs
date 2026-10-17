using System;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Explicit Train A / Train B references. Selection only changes which train receives throttle input;
    /// it never pauses, resets or alters the other train.</summary>
    public sealed class VelocityTrainRegistry : MonoBehaviour
    {
        [SerializeField] VelocityTrainController trainA;
        [SerializeField] VelocityTrainController trainB;

        VelocityTrainId selectedId = VelocityTrainId.A;

        public event Action<VelocityTrainId> SelectionChanged;

        public VelocityTrainController TrainA => trainA;
        public VelocityTrainController TrainB => trainB;
        public VelocityTrainId SelectedId => selectedId;
        public VelocityTrainController Selected => Get(selectedId);
        public int Count => (trainA != null ? 1 : 0) + (trainB != null ? 1 : 0);

        public bool IsValid => trainA != null && trainB != null && trainA != trainB
            && trainA.Id == VelocityTrainId.A && trainB.Id == VelocityTrainId.B;

        public void Configure(VelocityTrainController a, VelocityTrainController b)
        {
            trainA = a;
            trainB = b;
            ApplySelectionFlags();
        }

        public VelocityTrainController Get(VelocityTrainId id) { return id == VelocityTrainId.A ? trainA : trainB; }

        public bool Select(VelocityTrainId id)
        {
            bool changed = id != selectedId;
            selectedId = id;
            ApplySelectionFlags();
            SelectionChanged?.Invoke(id);
            return changed;
        }

        void ApplySelectionFlags()
        {
            if (trainA != null) trainA.SetSelected(selectedId == VelocityTrainId.A);
            if (trainB != null) trainB.SetSelected(selectedId == VelocityTrainId.B);
        }

        /// <summary>Routes throttle to the selected train only; the other train holds its own target speed.</summary>
        public void ApplyThrottle(float selectedThrottle)
        {
            if (trainA != null) trainA.SetThrottle(selectedId == VelocityTrainId.A ? selectedThrottle : 0f);
            if (trainB != null) trainB.SetThrottle(selectedId == VelocityTrainId.B ? selectedThrottle : 0f);
        }

        public void SetMotionEnabled(bool value)
        {
            if (trainA != null) trainA.SetMotionEnabled(value);
            if (trainB != null) trainB.SetMotionEnabled(value);
        }

        public void SetThrottleEnabled(bool value)
        {
            if (trainA != null) trainA.SetThrottleEnabled(value);
            if (trainB != null) trainB.SetThrottleEnabled(value);
        }

        public void FreezeAll()
        {
            if (trainA != null) trainA.Freeze();
            if (trainB != null) trainB.Freeze();
        }

        public void SetVisible(bool visible)
        {
            if (trainA != null) trainA.SetVisible(visible);
            if (trainB != null) trainB.SetVisible(visible);
        }
    }
}