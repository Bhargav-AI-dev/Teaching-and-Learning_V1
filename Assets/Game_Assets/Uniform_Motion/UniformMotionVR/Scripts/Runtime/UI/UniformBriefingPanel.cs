using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Level objective and Observe / Predict / Test instructions (also used for intro and topic panels).</summary>
    public sealed class UniformBriefingPanel : UniformModalPanel
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        [SerializeField] internal Renderer accentBar;
        MaterialPropertyBlock block;

        public void SetAccent(Color c)
        {
            if (accentBar == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            accentBar.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            accentBar.SetPropertyBlock(block);
        }
    }
}