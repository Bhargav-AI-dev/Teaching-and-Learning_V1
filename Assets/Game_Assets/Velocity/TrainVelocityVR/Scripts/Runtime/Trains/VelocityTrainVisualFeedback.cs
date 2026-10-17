using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// A/B colour, selection glow, alert outline and motion lines through MaterialPropertyBlocks, so no imported or
    /// shared material is ever edited or cloned per frame.
    /// </summary>
    public sealed class VelocityTrainVisualFeedback : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] VelocityTrainController train;
        [SerializeField] GameObject modelRoot;
        [SerializeField] Renderer[] tintRenderers = new Renderer[0];
        [SerializeField] Color bodyTint = new Color(0.35f, 0.55f, 1f);
        [SerializeField] Color accent = new Color(0.2f, 0.75f, 1f);
        [SerializeField] GameObject selectionHalo;
        [SerializeField] Renderer haloRenderer;
        [SerializeField] Transform[] motionLines = new Transform[0];
        [SerializeField] Renderer[] motionLineRenderers = new Renderer[0];
        [SerializeField] float motionLineFullLength = 3f;
        [SerializeField] GameObject[] decorations = new GameObject[0];

        MaterialPropertyBlock block;
        bool alert;
        bool modelVisible = true;

        public Color Accent => accent;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            ApplyTint();
        }

        public void Configure(VelocityTrainController owner, Color tint, Color accentColor)
        {
            train = owner;
            bodyTint = tint;
            accent = accentColor;
            if (block == null) block = new MaterialPropertyBlock();
            ApplyTint();
        }

        void ApplyTint()
        {
            for (int i = 0; i < tintRenderers.Length; i++)
            {
                var r = tintRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, bodyTint);
                block.SetColor(EmissionColorId, Color.black);
                r.SetPropertyBlock(block);
            }
        }

        public void SetAlert(bool value) { alert = value; }

        public void SetModelVisible(bool visible)
        {
            modelVisible = visible;
            if (modelRoot != null) modelRoot.SetActive(visible);
            for (int i = 0; i < decorations.Length; i++) if (decorations[i] != null) decorations[i].SetActive(visible);
            if (!visible && selectionHalo != null) selectionHalo.SetActive(false);
            for (int i = 0; i < motionLines.Length; i++) if (motionLines[i] != null) motionLines[i].gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (train == null || !modelVisible) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            Color glow = Color.black;
            if (alert) glow = Color.red * (0.4f + 0.6f * pulse);
            else if (train.Selected) glow = accent * (0.18f + 0.12f * pulse);

            for (int i = 0; i < tintRenderers.Length; i++)
            {
                var r = tintRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(EmissionColorId, glow);
                r.SetPropertyBlock(block);
            }

            if (selectionHalo != null)
            {
                bool show = alert || train.Selected;
                if (selectionHalo.activeSelf != show) selectionHalo.SetActive(show);
                if (show && haloRenderer != null)
                {
                    haloRenderer.GetPropertyBlock(block);
                    Color c = alert ? new Color(1f, 0.1f, 0.1f, 0.35f + 0.3f * pulse) : new Color(accent.r, accent.g, accent.b, 0.22f + 0.12f * pulse);
                    block.SetColor(BaseColorId, c);
                    haloRenderer.SetPropertyBlock(block);
                }
            }

            float max = train.Motor.MaximumSpeed > 0f ? train.Motor.MaximumSpeed : 8f;
            float speedNorm = Mathf.Clamp01(train.CurrentSpeed / max);
            bool moving = speedNorm > 0.03f;
            for (int i = 0; i < motionLines.Length; i++)
            {
                var line = motionLines[i];
                if (line == null) continue;
                if (line.gameObject.activeSelf != moving) line.gameObject.SetActive(moving);
                if (!moving) continue;
                var s = line.localScale;
                s.z = Mathf.Lerp(0.3f, motionLineFullLength, speedNorm);
                line.localScale = s;
            }
            for (int i = 0; i < motionLineRenderers.Length; i++)
            {
                var r = motionLineRenderers[i];
                if (r == null || !moving) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, new Color(accent.r, accent.g, accent.b, 0.25f + 0.5f * speedNorm));
                r.SetPropertyBlock(block);
            }
        }
    }
}