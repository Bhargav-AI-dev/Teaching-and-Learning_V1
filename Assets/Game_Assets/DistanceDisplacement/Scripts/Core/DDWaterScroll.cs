using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>Slowly scrolls the pond's normal map so the water looks alive.</summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class DDWaterScroll : MonoBehaviour
    {
        public Vector2 speed = new Vector2(0.015f, 0.01f);
        public Vector2 tiling = new Vector2(6f, 6f);
        Renderer target;
        MaterialPropertyBlock block;
        static readonly int BumpId = Shader.PropertyToID("_BumpMap_ST");

        void Awake() { target = GetComponent<Renderer>(); block = new MaterialPropertyBlock(); }

        void Update()
        {
            target.GetPropertyBlock(block);
            var o = speed * Time.time;
            block.SetVector(BumpId, new Vector4(tiling.x, tiling.y, o.x % 1f, o.y % 1f));
            target.SetPropertyBlock(block);
        }
    }
}
