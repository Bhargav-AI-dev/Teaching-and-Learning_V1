using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>Head-locked dark ring that narrows the view while the thumbstick moves the player (reduces motion sickness).</summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class ComfortVignette : MonoBehaviour
    {
        public float maxAlpha = 0.85f;
        public float speed = 4f;
        float target, current;
        MeshRenderer meshRenderer;
        MaterialPropertyBlock block;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static Texture2D ring;

        void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            if (ring == null)
            {
                const int size = 128;
                ring = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "DD vignette ring" };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.85f, r));
                        pixels[y * size + x] = new Color32(0, 0, 0, (byte)(a * 255));
                    }
                ring.SetPixels32(pixels);
                ring.Apply();
            }
            block = new MaterialPropertyBlock();
            Apply();
        }

        public void SetTarget(float amount) { target = Mathf.Clamp01(amount); }

        void LateUpdate()
        {
            current = Mathf.MoveTowards(current, target, speed * Time.deltaTime);
            Apply();
        }

        void Apply()
        {
            if (meshRenderer == null) return;
            meshRenderer.enabled = current > 0.01f;
            meshRenderer.GetPropertyBlock(block);
            block.SetTexture(BaseMapId, ring);
            block.SetColor(BaseColorId, new Color(0f, 0f, 0f, current * maxAlpha));
            meshRenderer.SetPropertyBlock(block);
        }
    }
}
