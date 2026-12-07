using System.Collections;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Head-locked black quad used for brief fades around resets (no camera motion, no flashing).</summary>
    public sealed class NSFade : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public Renderer quad;
        public float duration = 0.35f;

        MaterialPropertyBlock block;
        float alpha = -1f;

        /// <summary>True while any part of the fade covers the view (gameplay input is blocked).</summary>
        public bool Busy { get { return Alpha > 0.001f; } }
        public float Alpha { get { return Mathf.Max(0f, alpha); } }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            Set(0f);
        }

        public IEnumerator FadeOut() { return FadeTo(1f); }
        public IEnumerator FadeIn() { return FadeTo(0f); }

        public IEnumerator FadeTo(float target)
        {
            float start = Alpha;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                Set(Mathf.Lerp(start, target, Mathf.Clamp01(t / duration)));
                yield return null;
            }
            Set(target);
        }

        public void Set(float a)
        {
            alpha = a;
            if (quad == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            quad.enabled = a > 0.001f;
            quad.GetPropertyBlock(block);
            block.SetColor(BaseColorId, new Color(0f, 0f, 0f, a));
            quad.SetPropertyBlock(block);
        }
    }
}
