using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Pre-built target instances: three stand targets (Level 1), one rail target (Levels 2 and 3) and the
    /// replay ghost. Nothing is instantiated or destroyed during play.</summary>
    public sealed class UniformTargetPool : MonoBehaviour
    {
        [SerializeField] internal UniformTargetMover[] standTargets = new UniformTargetMover[3];
        [SerializeField] internal UniformTargetMover railTarget;
        [SerializeField] internal UniformTargetView ghostTarget;

        public UniformTargetMover Stand(int slot) { return standTargets[slot]; }
        public int StandCount => standTargets.Length;
        public UniformTargetMover Rail => railTarget;
        public UniformTargetView Ghost => ghostTarget;

        public void HideAll()
        {
            for (int i = 0; i < standTargets.Length; i++) if (standTargets[i] != null) standTargets[i].Hide();
            if (railTarget != null) railTarget.Hide();
            if (ghostTarget != null) ghostTarget.SetState(UniformTargetVisualState.Hidden);
        }
    }
}