// ScreenFader: a navy quad just in front of a camera; fades out over 0.3 s on every level change (seamless transition).
using UnityEngine;

namespace SpeedParcelSort
{
    public class ScreenFader : MonoBehaviour
    {
        public Renderer quad;
        public Color color = new Color(0.008f, 0.098f, 0.318f, 1f);
        public float duration = 0.3f;
        float t;
        MaterialPropertyBlock mpb;
        static readonly int BaseId = Shader.PropertyToID("_BaseColor");

        public void Flash() { t = duration; Apply(1f); }

        void Update()
        {
            if (t <= 0f) { if (quad && quad.enabled) quad.enabled = false; return; }
            t -= Time.deltaTime;
            Apply(Mathf.Clamp01(t / duration));
        }

        void Apply(float a)
        {
            if (!quad) return;
            quad.enabled = a > 0.001f;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            var c = color; c.a = a;
            quad.GetPropertyBlock(mpb);
            mpb.SetColor(BaseId, c);
            quad.SetPropertyBlock(mpb);
        }
    }
}