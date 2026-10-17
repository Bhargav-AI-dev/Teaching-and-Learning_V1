using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>The right-hand 3 LEVELS board: LOCKED / CURRENT / COMPLETE for every level, unlocked in order.</summary>
    public sealed class VelocityLevelBoard : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] VelocityLevelBoardRow[] rows = new VelocityLevelBoardRow[3];

        MaterialPropertyBlock block;
        readonly VelocityLevelBoardState[] shown = new VelocityLevelBoardState[3];

        public VelocityLevelBoardState Shown(int level) { return shown[Mathf.Clamp(level, 0, 2)]; }

        public void Refresh(VelocitySessionProgress progress, bool inAssessment)
        {
            if (progress == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            for (int i = 0; i < rows.Length && i < 3; i++)
            {
                var state = progress.BoardState(i, inAssessment);
                shown[i] = state;
                var row = rows[i];
                if (row == null) continue;
                if (row.stateText != null)
                    row.stateText.text = state == VelocityLevelBoardState.Complete ? "<color=#5CFF7A>COMPLETE</color>" : state == VelocityLevelBoardState.Current ? "<color=#FFD54A>CURRENT</color>" : "<color=#9AA3AF>LOCKED</color>";
                if (row.badge != null)
                {
                    Color c = state == VelocityLevelBoardState.Locked ? new Color(0.35f, 0.37f, 0.4f) : row.accent;
                    row.badge.GetPropertyBlock(block);
                    block.SetColor(BaseColorId, c);
                    block.SetColor(EmissionColorId, state == VelocityLevelBoardState.Current ? c * 0.6f : Color.black);
                    row.badge.SetPropertyBlock(block);
                }
                if (row.lockIcon != null) row.lockIcon.SetActive(state == VelocityLevelBoardState.Locked);
                if (row.tickIcon != null) row.tickIcon.SetActive(state == VelocityLevelBoardState.Complete);
            }
        }
    }
}