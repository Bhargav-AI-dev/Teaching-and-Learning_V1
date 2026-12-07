using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Head-locked radial vignette that fades in while guided locomotion is moving (optional comfort aid).</summary>
    public sealed class NSComfortVignette : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        public Renderer quad;
        public NSGuidedLocomotion locomotion;
        public bool vignetteEnabled = true;
        [Range(0f, 1f)] public float maxAlpha = 0.85f;
        public float fadeSpeed = 4f;

        MaterialPropertyBlock block;
        Texture2D texture;
        float alpha = -1f;
        float target;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            texture = BuildTexture(64);
            if (quad != null)
            {
                quad.GetPropertyBlock(block);
                block.SetTexture(BaseMapId, texture);
                quad.SetPropertyBlock(block);
            }
            SetAlpha(0f);
        }

        void OnDestroy()
        {
            if (texture != null) Destroy(texture);
        }

        static Texture2D BuildTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.95f, r));
                    px[y * size + x] = new Color32(0, 0, 0, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        void LateUpdate()
        {
            bool moving = locomotion != null && locomotion.CurrentSpeed > 0.05f;
            target = vignetteEnabled && moving ? maxAlpha : 0f;
            float a = Mathf.MoveTowards(Mathf.Max(0f, alpha), target, fadeSpeed * Time.deltaTime);
            SetAlpha(a);
        }

        void SetAlpha(float a)
        {
            if (Mathf.Approximately(a, alpha)) return;
            alpha = a;
            if (quad == null) return;
            quad.enabled = a > 0.001f;
            quad.GetPropertyBlock(block);
            block.SetColor(BaseColorId, new Color(1f, 1f, 1f, a));
            quad.SetPropertyBlock(block);
        }
    }
}
