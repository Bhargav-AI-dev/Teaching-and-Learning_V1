using System;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Head-locked fade and comfort vignette (quads in front of the camera), and the play-space check that pauses a
    /// crossing when the tracked head wanders too far from the route body. It never moves or rotates the camera.
    /// </summary>
    public sealed class SkyBridgeComfortController : MonoBehaviour
    {
        public Transform head;
        public Transform body;
        public Renderer fade;
        public Renderer vignette;
        public Color fadeColor = Color.black;
        public Color collapseTint = new Color(0.55f, 0.05f, 0.04f, 1f);

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock block;
        float fadeAlpha, fadeTarget, fadeSpeed;
        float vignetteAlpha, vignetteTarget;
        Color vignetteColor = Color.black;
        Action fadeDone;

        public bool Fading => fadeDone != null || !Mathf.Approximately(fadeAlpha, fadeTarget);
        public float FadeAlpha => fadeAlpha;

        void Awake() { ApplyFade(); ApplyVignette(); }

        /// <summary>Fades to alpha (0 clear, 1 covered) over seconds; then calls done once. A fade out uses the given
        /// colour (black by default, cloud white after a fall); a fade in keeps the current colour.</summary>
        public void FadeTo(float alpha, float seconds, Action done = null, Color? color = null)
        {
            if (color.HasValue) fadeColor = color.Value;
            else if (alpha > fadeAlpha) fadeColor = Color.black;
            fadeTarget = Mathf.Clamp01(alpha);
            fadeSpeed = seconds > 0f ? 1f / seconds : 1000f;
            fadeDone = done;
        }

        /// <summary>Black at once (before a cut such as a level change), then fade in with FadeTo(0, …).</summary>
        public void Blackout()
        {
            fadeColor = Color.black;
            fadeAlpha = fadeTarget = 1f;
            fadeDone = null;
            ApplyFade();
        }

        public void SetVignette(float strength, bool warning = false)
        {
            vignetteTarget = Mathf.Clamp01(strength);
            vignetteColor = warning ? collapseTint : Color.black;
        }

        /// <summary>Real-time step (fades also run while the lesson is paused for a transition).</summary>
        public void Tick(float dt)
        {
            if (!Mathf.Approximately(fadeAlpha, fadeTarget))
            {
                fadeAlpha = Mathf.MoveTowards(fadeAlpha, fadeTarget, fadeSpeed * dt);
                ApplyFade();
            }
            else if (fadeDone != null)
            {
                var d = fadeDone;
                fadeDone = null;
                d();
            }
            if (!Mathf.Approximately(vignetteAlpha, vignetteTarget))
            {
                vignetteAlpha = Mathf.MoveTowards(vignetteAlpha, vignetteTarget, 2.5f * dt);
                ApplyVignette();
            }
        }

        /// <summary>Horizontal distance of the tracked head from the route body (play-space centre).</summary>
        public float HeadOffset
        {
            get
            {
                if (head == null || body == null) return 0f;
                var d = head.position - body.position;
                d.y = 0f;
                return d.magnitude;
            }
        }

        void ApplyFade()
        {
            if (fade == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            fade.enabled = fadeAlpha > 0.001f;
            fade.GetPropertyBlock(block);
            block.SetColor(BaseColor, new Color(fadeColor.r, fadeColor.g, fadeColor.b, fadeAlpha));
            fade.SetPropertyBlock(block);
        }

        void ApplyVignette()
        {
            if (vignette == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            vignette.enabled = vignetteAlpha > 0.001f;
            vignette.GetPropertyBlock(block);
            block.SetColor(BaseColor, new Color(vignetteColor.r, vignetteColor.g, vignetteColor.b, vignetteAlpha));
            vignette.SetPropertyBlock(block);
        }
    }
}
