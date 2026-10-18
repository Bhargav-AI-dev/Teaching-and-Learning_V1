// BeltSurfaceScroller: scrolls the chevron belt texture by offset = (D / tileLength) mod 1, where D is the belt distance
// travelled. The mesh UV v = z / tileLength, so a chevron moves exactly with the parcels (validation V-04).
using UnityEngine;

namespace SpeedParcelSort
{
    public class BeltSurfaceScroller : MonoBehaviour
    {
        public ConveyorBelt belt;
        public Renderer surfaceRenderer;
        public float tileLength = 0.6f;
        public float CurrentOffset { get; private set; }
        public double CurrentDistance { get; private set; }

        MaterialPropertyBlock mpb;
        static readonly int StId = Shader.PropertyToID("_BaseMap_ST");

        public void SetDistance(double d)
        {
            CurrentDistance = d;
            double o = d / tileLength;
            CurrentOffset = (float)(o - System.Math.Floor(o));
            if (!surfaceRenderer) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            surfaceRenderer.GetPropertyBlock(mpb);
            mpb.SetVector(StId, new Vector4(1f, 1f, 0f, CurrentOffset));
            surfaceRenderer.SetPropertyBlock(mpb);
        }

        /// <summary>World z of the chevron tip nearest to worldZ (used by validation V-04).</summary>
        public float ChevronPhase(float localZ)
        {
            double u = localZ / tileLength + CurrentOffset;
            return (float)(u - System.Math.Floor(u));
        }
    }
}