using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Waterfall pouring off the island edge: a strip mesh whose stripe texture scrolls downward (UV offset through a
    /// MaterialPropertyBlock, so the shared material asset is never modified). The texture is generated once at runtime.
    /// </summary>
    public sealed class NSWaterfall : MonoBehaviour
    {
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");
        static Texture2D sharedTexture;

        public Renderer target;
        public float speed = 0.6f;
        public Vector2 tiling = new Vector2(1f, 3f);

        MaterialPropertyBlock block;
        float offset;

        void Awake()
        {
            if (target == null) target = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            if (sharedTexture == null) sharedTexture = BuildTexture();
            if (target != null)
            {
                target.GetPropertyBlock(block);
                block.SetTexture(BaseMapId, sharedTexture);
                target.SetPropertyBlock(block);
            }
            offset = Random.value;
        }

        static Texture2D BuildTexture()
        {
            const int w = 32, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, name = "NS_WaterfallStripes" };
            var px = new Color32[w * h];
            var rng = new System.Random(11);
            float[] lane = new float[w];
            for (int x = 0; x < w; x++) lane[x] = (float)rng.NextDouble();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float streak = 0.55f + 0.45f * Mathf.Sin((y / (float)h + lane[x]) * Mathf.PI * 6f);
                    float edge = Mathf.Sin(x / (float)(w - 1) * Mathf.PI);   // softer at the sides
                    float a = Mathf.Clamp01(streak * edge * 0.9f);
                    byte b = (byte)(200 + 55 * streak);
                    px[y * w + x] = new Color32((byte)(170 + 60 * streak), b, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        void Update()
        {
            if (target == null) return;
            offset = (offset + speed * Time.deltaTime) % 1f;
            target.GetPropertyBlock(block);
            block.SetVector(BaseMapStId, new Vector4(tiling.x, tiling.y, 0f, offset));
            target.SetPropertyBlock(block);
        }
    }
}
