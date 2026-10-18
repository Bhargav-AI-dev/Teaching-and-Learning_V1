using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Anchors and renderer list of an assembled rocket prefab (launch or landing). Wired by the editor assembler.</summary>
    public sealed class ArRocketAssetAssembly : MonoBehaviour
    {
        /// <summary>Main exhaust origin (base of the engines).</summary>
        public Transform exhaustAnchor;
        public Transform[] boosterExhaustAnchors = new Transform[0];
        public Transform noseTip;
        /// <summary>Lowest point that touches the pad (base of the stack or the feet plane).</summary>
        public Transform baseAnchor;
        public Transform[] feetAnchors = new Transform[0];
        public Transform[] fins = new Transform[0];
        public Renderer[] renderers = new Renderer[0];
        public float stackHeight = 45f;
        public bool isLanding;

        /// <summary>Combined bounds of all renderers in world space.</summary>
        public Bounds WorldBounds()
        {
            var r = renderers.Length > 0 ? renderers : GetComponentsInChildren<Renderer>();
            if (r.Length == 0) return new Bounds(transform.position, Vector3.one);
            var b = r[0].bounds;
            for (int i = 1; i < r.Length; i++) b.Encapsulate(r[i].bounds);
            return b;
        }
    }
}
