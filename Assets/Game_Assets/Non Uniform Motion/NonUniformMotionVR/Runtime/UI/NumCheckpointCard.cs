using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>One floating checkpoint card (title, subtitle, value box, stem and anchor dot).</summary>
    public sealed class NumCheckpointCard : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public TMP_Text title;
        public TMP_Text value;
        public Renderer valueBox;
        public Renderer valueBorder;
        public Renderer anchorDot;
        public Renderer stem;
        public Renderer[] bodyRenderers = new Renderer[0];
        public GameObject highlightGlow;

        public float HeightAboveRail { get; set; } = 4f;

        /// <summary>Stretches the stem so it always reaches the anchor dot on the rail, whatever the card scale.</summary>
        public void FitStem()
        {
            if (stem == null) return;
            float unit = stem.transform.parent != null ? stem.transform.parent.lossyScale.y : 1f;
            if (unit <= 1e-4f) return;
            float len = Mathf.Max(0.05f, HeightAboveRail / unit - 1.16f);
            var t = stem.transform;
            t.localScale = new Vector3(t.localScale.x, len, 1f);
            t.localPosition = new Vector3(t.localPosition.x, -1.16f - len * 0.5f, t.localPosition.z);
        }

        public string CheckpointId { get; set; }
        public float Distance { get; set; }
        public float PassedTime { get; set; } = -1f;
        public float Alpha { get; private set; } = 1f;
        public string BaseTitle { get; set; } = "";
        MaterialPropertyBlock block;
        Color accent = Color.white;

        public void SetAccent(Color c)
        {
            accent = c;
            Tint(valueBox, new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.45f, 1f));
            Tint(valueBorder, c);
            Tint(anchorDot, Color.white);
            Tint(stem, c);
        }

        void Tint(Renderer r, Color c)
        {
            if (r == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, new Color(c.r, c.g, c.b, c.a * Alpha));
            r.SetPropertyBlock(block);
        }

        public void SetAlpha(float a)
        {
            Alpha = Mathf.Clamp01(a);
            if (title != null) title.alpha = Alpha;
            if (value != null) value.alpha = Alpha;
            SetAccent(accent);
            foreach (var r in bodyRenderers)
            {
                if (r == null) continue;
                if (block == null) block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, new Color(0.07f, 0.09f, 0.14f, 0.92f * Alpha));
                r.SetPropertyBlock(block);
            }
        }
    }
}