using System.Collections;
using TMPro;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>A waist-high rounded stone with a number plate ("5 m"). It glows amber once the walker passes it.</summary>
    public sealed class DistanceMarker : MonoBehaviour
    {
        public float arcValue;
        public TMP_Text label;
        public Renderer plate;
        public Renderer stone;
        public Transform body;
        public bool returnLeg;
        public bool Reached { get; private set; }
        MaterialPropertyBlock block;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color Amber = new Color(1f, 0.62f, 0.12f);

        public void ResetState(bool hidden)
        {
            Reached = false;
            ApplyGlow(0f);
            if (body != null) body.localPosition = hidden ? Vector3.down * 1.4f : Vector3.zero;
            gameObject.SetActive(!hidden);
        }

        public void SetReached(bool reached)
        {
            Reached = reached;
            ApplyGlow(reached ? 1f : 0f);
            if (reached) DDEventBus.RaiseMarker(this);
        }

        /// <summary>Highlights the stone for a while (feedback), then returns to its normal look.</summary>
        public void Flash(float seconds) { if (isActiveAndEnabled) StartCoroutine(FlashRoutine(seconds)); }

        IEnumerator FlashRoutine(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) { ApplyGlow(0.6f + 0.6f * Mathf.Abs(Mathf.Sin(Time.time * 6f))); yield return null; }
            ApplyGlow(Reached ? 1f : 0f);
        }

        /// <summary>Level 3 return stones rise out of the ground at the turnaround.</summary>
        public void RiseUp(float delay) { gameObject.SetActive(true); StartCoroutine(Rise(delay)); }

        IEnumerator Rise(float delay)
        {
            if (body == null) yield break;
            body.localPosition = Vector3.down * 1.4f;
            yield return new WaitForSeconds(delay);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f)
            {
                body.localPosition = Vector3.down * 1.4f * (1f - Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            body.localPosition = Vector3.zero;
        }

        void ApplyGlow(float amount)
        {
            if (block == null) block = new MaterialPropertyBlock();
            if (plate != null)
            {
                plate.GetPropertyBlock(block);
                block.SetColor(EmissionId, Amber * (amount * 2.4f));
                block.SetColor(BaseColorId, Color.Lerp(new Color(0.16f, 0.13f, 0.1f), Amber, amount));
                plate.SetPropertyBlock(block);
            }
            if (label != null) label.color = amount > 0.01f ? Color.white : new Color(1f, 0.85f, 0.55f);
        }
    }
}
