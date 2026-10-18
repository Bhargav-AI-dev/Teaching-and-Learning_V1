using System.Collections;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Black fade sphere around the head. Used only while the whole station is moved between the launch yard and the landing field.</summary>
    public sealed class ArScreenFader : MonoBehaviour
    {
        public Renderer fadeRenderer;
        public float duration = 0.6f;

        float alpha;
        MaterialPropertyBlock block;

        public float Alpha { get { return alpha; } }
        public bool IsFadedOut { get { return alpha >= 0.999f; } }

        public void SetAlpha(float a)
        {
            alpha = Mathf.Clamp01(a);
            if (fadeRenderer == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            fadeRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", new Color(0f, 0f, 0f, alpha));
            fadeRenderer.SetPropertyBlock(block);
            fadeRenderer.enabled = alpha > 0.001f;
        }

        public IEnumerator FadeTo(float target)
        {
            float start = alpha;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                SetAlpha(Mathf.Lerp(start, target, Mathf.Clamp01(t / duration)));
                yield return null;
            }
            SetAlpha(target);
        }
    }
}
