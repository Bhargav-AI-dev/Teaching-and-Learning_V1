using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>Smooth pop-in: every time the window is shown it grows from slightly smaller to full size.</summary>
    public sealed class VelocityPopupAnimator : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] float seconds = 0.22f;
        [SerializeField, Range(0.3f, 1f)] float startScale = 0.82f;

        Vector3 baseScale;
        bool cached;
        float t;

        void Awake() { Cache(); }
        void Cache() { if (cached) return; baseScale = transform.localScale; cached = true; }

        void OnEnable()
        {
            Cache();
            t = 0f;
            transform.localScale = baseScale * startScale;
        }

        void OnDisable() { if (cached) transform.localScale = baseScale; }

        void Update()
        {
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / seconds);
            float e = 1f - (1f - t) * (1f - t) * (1f - t);
            transform.localScale = baseScale * Mathf.LerpUnclamped(startScale, 1f, e);
        }
    }
}