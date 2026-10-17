using System.Collections;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>Head-locked black quad used for the 0.4 s fades between levels.</summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class DDScreenFade : MonoBehaviour
    {
        MeshRenderer meshRenderer;
        MaterialPropertyBlock block;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        public float Alpha { get; private set; }

        void Awake() { meshRenderer = GetComponent<MeshRenderer>(); Set(0f); }

        public void Set(float alpha)
        {
            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
            if (block == null) block = new MaterialPropertyBlock();
            Alpha = alpha;
            meshRenderer.enabled = alpha > 0.001f;
            meshRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, new Color(0f, 0f, 0f, alpha));
            meshRenderer.SetPropertyBlock(block);
        }

        public IEnumerator FadeTo(float alpha, float seconds)
        {
            float from = Alpha;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds))
            {
                Set(Mathf.Lerp(from, alpha, t));
                yield return null;
            }
            Set(alpha);
        }
    }
}
