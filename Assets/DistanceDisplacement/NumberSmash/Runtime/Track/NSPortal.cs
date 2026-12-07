using System.Collections;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Local exit portal. Closed: a dim violet ring. Opening (after Level 3): the inner swirl grows, two rings counter-rotate
    /// through rainbow colours and glowing orbs spiral around it. It never loads another scene (no routing changes).
    /// Smooth colour changes only, no flashing.
    /// </summary>
    public sealed class NSPortal : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public Renderer ring;
        public Transform innerDisc;
        public Renderer innerRenderer;
        [Tooltip("Optional second ring that counter-rotates when open.")]
        public Transform outerRing;
        public Renderer outerRingRenderer;
        [Tooltip("Optional orbs that spiral around the portal when open.")]
        public Transform[] orbs;
        public float spinSpeed = 25f;
        public float orbitRadius = 1.6f;

        MaterialPropertyBlock block;
        Coroutine routine;
        float openAmount;
        public bool IsOpen { get; private set; }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            Close();
        }

        public void Close()
        {
            IsOpen = false;
            openAmount = 0f;
            if (routine != null) { StopCoroutine(routine); routine = null; }
            if (innerDisc != null) { innerDisc.localScale = Vector3.one * 0.001f; innerDisc.gameObject.SetActive(false); }
            if (orbs != null) foreach (var o in orbs) if (o != null) o.gameObject.SetActive(false);
            SetColor(ring, NSPalette.Purple, 0.6f);
            SetColor(outerRingRenderer, NSPalette.Purple * 0.8f, 0.4f);
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(OpenRoutine());
        }

        IEnumerator OpenRoutine()
        {
            if (innerDisc != null) innerDisc.gameObject.SetActive(true);
            if (orbs != null) foreach (var o in orbs) if (o != null) o.gameObject.SetActive(true);
            float t = 0f;
            while (t < 2f)
            {
                t += Time.deltaTime;
                openAmount = Mathf.SmoothStep(0f, 1f, t / 2f);
                // a gentle overshoot makes the opening feel energetic without flashing
                float s = openAmount * (1f + 0.12f * Mathf.Sin(openAmount * Mathf.PI));
                if (innerDisc != null) innerDisc.localScale = Vector3.one * Mathf.Max(0.001f, s);
                yield return null;
            }
            openAmount = 1f;
            routine = null;
        }

        void SetColor(Renderer r, Color c, float glow)
        {
            if (r == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            block.SetColor(EmissionColorId, c * glow);
            r.SetPropertyBlock(block);
        }

        void Update()
        {
            if (!IsOpen) return;
            float time = Time.time;
            Color a = Color.HSVToRGB(Mathf.Repeat(time * 0.08f, 1f), 0.7f, 1f);
            Color b = Color.HSVToRGB(Mathf.Repeat(time * 0.08f + 0.5f, 1f), 0.7f, 1f);
            SetColor(ring, a, 0.6f + 2.4f * openAmount);
            SetColor(outerRingRenderer, b, 0.5f + 2f * openAmount);
            if (innerDisc != null) innerDisc.Rotate(0f, 0f, spinSpeed * Time.deltaTime, Space.Self);
            if (ring != null) ring.transform.Rotate(0f, 0f, -spinSpeed * 0.4f * Time.deltaTime, Space.Self);
            if (outerRing != null) outerRing.Rotate(0f, 0f, spinSpeed * 0.7f * Time.deltaTime, Space.Self);
            if (orbs != null)
                for (int i = 0; i < orbs.Length; i++)
                {
                    if (orbs[i] == null) continue;
                    float ang = time * 0.9f + i * Mathf.PI * 2f / orbs.Length;
                    float r = orbitRadius * (0.85f + 0.15f * Mathf.Sin(time * 1.3f + i)) * openAmount;
                    orbs[i].localPosition = new Vector3(Mathf.Cos(ang) * r, 1.25f + Mathf.Sin(ang) * r, Mathf.Sin(time * 2f + i) * 0.15f);
                }
        }
    }
}
