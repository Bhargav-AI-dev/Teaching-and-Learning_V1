using System;
using System.Collections;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Comfort fade: a camera-attached quad rendered on top. Never moves or rotates the camera itself.</summary>
    public sealed class EomScreenFader : MonoBehaviour
    {
        public Renderer fadeQuad;
        public float duration = 0.35f;
        float alpha;
        MaterialPropertyBlock mpb;
        public bool Busy { get; private set; }

        void Awake() { Apply(0f); }

        void Apply(float a)
        {
            alpha = a;
            if (fadeQuad == null) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            fadeQuad.enabled = a > 0.001f;
            fadeQuad.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", new Color(0.02f, 0.03f, 0.06f, a));
            fadeQuad.SetPropertyBlock(mpb);
        }

        /// <summary>Fades out, runs the action while dark, fades back in. Falls back to an immediate call when inactive.</summary>
        public void FadeThrough(Action whileDark)
        {
            if (!isActiveAndEnabled || duration <= 0f) { if (whileDark != null) whileDark(); return; }
            StartCoroutine(Run(whileDark));
        }

        IEnumerator Run(Action whileDark)
        {
            Busy = true;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime) { Apply(Mathf.Clamp01(t / duration)); yield return null; }
            Apply(1f);
            try { if (whileDark != null) whileDark(); }
            catch (Exception e) { Debug.LogException(e); }
            yield return null;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime) { Apply(1f - Mathf.Clamp01(t / duration)); yield return null; }
            Apply(0f);
            Busy = false;
        }
    }
}