using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Landing pad dressing: a soft shadow marker that follows the rocket's true lateral offset on the pad and a target ring that
    /// turns green when the rocket is inside the allowed offset. Colour is paired with the ring size (the 1.5 m circle is drawn).
    /// </summary>
    public sealed class ArLandingPadView : MonoBehaviour
    {
        public ArRocketSimulationController simulation;
        public Transform shadowMarker;
        public Renderer targetRing;
        public Color outsideColor = new Color(0.95f, 0.8f, 0.2f);
        public Color insideColor = new Color(0.25f, 0.95f, 0.45f);
        public float padRadius = 7f;

        MaterialPropertyBlock block;
        bool lastInside;

        public bool Inside { get { return lastInside; } }

        void LateUpdate()
        {
            if (simulation == null || !simulation.IsPrepared || simulation.Variant == null || simulation.Variant.kind != ArMissionKind.Landing) { if (shadowMarker != null && shadowMarker.gameObject.activeSelf) shadowMarker.gameObject.SetActive(false); return; }
            if (shadowMarker != null)
            {
                if (!shadowMarker.gameObject.activeSelf) shadowMarker.gameObject.SetActive(true);
                var p = simulation.Origin;
                shadowMarker.position = new Vector3(p.x + (float)simulation.Alignment.Offset, p.y + 0.03f, p.z);
            }
            bool inside = System.Math.Abs(simulation.Alignment.Offset) <= simulation.Variant.maxPadOffset;
            if (targetRing != null && (inside != lastInside || block == null))
            {
                if (block == null) block = new MaterialPropertyBlock();
                targetRing.GetPropertyBlock(block);
                block.SetColor("_BaseColor", inside ? insideColor : outsideColor);
                targetRing.SetPropertyBlock(block);
            }
            lastInside = inside;
        }
    }
}
