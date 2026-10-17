using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>One-way target motion along a straight line. A target may only be moved back to a start position
    /// while it is hidden and not running, so the learner never sees it jump, wrap or reverse.</summary>
    public sealed class UniformTargetMover : MonoBehaviour
    {
        [SerializeField] internal UniformMotionBody body;
        [SerializeField] internal UniformTargetView view;
        [SerializeField] internal UniformVelocityArrow arrow;
        [SerializeField] internal int slotIndex;

        public UniformMotionBody Body => body;
        public UniformTargetView View => view;
        public UniformVelocityArrow Arrow => arrow;
        public int SlotIndex => slotIndex;
        public bool IsHidden => view == null || !view.IsVisible;
        public bool IsRunning => body != null && body.IsActive;
        public Vector3 Position => body.transform.position;

        /// <summary>Moves the hidden target to a start position. Returns false (and does nothing) if it is visible or running.</summary>
        public bool TryResetHidden(Vector3 position)
        {
            if (!IsHidden || IsRunning) return false;
            body.Place(position);
            return true;
        }

        /// <summary>Hide, place and show in one call (used between trials).</summary>
        public void Relocate(Vector3 position, UniformTargetVisualState state)
        {
            Hide();
            TryResetHidden(position);
            Show(state);
        }

        public void Show(UniformTargetVisualState state) { if (view != null) view.SetState(state); }

        public void Hide()
        {
            if (body != null) body.Halt();
            if (view != null) view.SetState(UniformTargetVisualState.Hidden);
            if (arrow != null) arrow.Hide();
        }

        public void BeginRun(UniformMotionSegment segment) { body.Begin(segment); }

        public void StopRun() { body.Halt(); }

        public void ApplyTime(float time) { body.ApplyTime(time); }
    }
}