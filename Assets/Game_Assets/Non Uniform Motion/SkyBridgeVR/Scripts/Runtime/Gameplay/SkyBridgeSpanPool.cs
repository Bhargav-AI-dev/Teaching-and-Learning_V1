using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>The six prebuilt span views (the most any level uses). Nothing is instantiated during play.</summary>
    public sealed class SkyBridgeSpanPool : MonoBehaviour
    {
        public const int Capacity = 6;
        public SkyBridgeSpanView[] spans = new SkyBridgeSpanView[Capacity];

        public SkyBridgeSpanView this[int i] => spans[i];
        public int Count => spans.Length;

        public void HideAll()
        {
            foreach (var s in spans) if (s != null) s.SetState(SkyBridgeSpanState.Unused);
        }
    }
}
