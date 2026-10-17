using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>Velocity arrow ahead of the cart: points along the path tangent (it turns in curves even when the speed
    /// does not change) and grows with speed. Colour shows the speed trend.</summary>
    public sealed class NumMotionArrowRenderer : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public NumMotionRecorder recorder;
        public Transform arrow;
        public Renderer[] arrowRenderers = new Renderer[0];
        public float minLength = 0.4f;
        public float metresPerMps = 0.08f;
        public Color speedingUp = new Color(1f, 0.45f, 0.15f);
        public Color slowingDown = new Color(0.2f, 0.55f, 1f);
        public Color steady = new Color(0.25f, 0.9f, 0.4f);
        MaterialPropertyBlock block;

        void LateUpdate()
        {
            if (recorder == null || arrow == null) return;
            var s = recorder.Current;
            bool show = s.speed > 0.2f && s.tangent.sqrMagnitude > 0.5f;
            if (arrow.gameObject.activeSelf != show) arrow.gameObject.SetActive(show);
            if (!show) return;
            arrow.rotation = Quaternion.LookRotation(s.tangent, Vector3.up);
            float len = minLength + s.speed * metresPerMps;
            arrow.localScale = new Vector3(1f, 1f, len);
            Color c = s.longitudinalAcceleration > 0.3f ? speedingUp : s.longitudinalAcceleration < -0.3f ? slowingDown : steady;
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var r in arrowRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, c);
                r.SetPropertyBlock(block);
            }
        }
    }
}