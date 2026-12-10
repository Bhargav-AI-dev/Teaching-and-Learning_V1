using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Lays out the measured route for an attempt from the data: spans at their analytical positions on one straight
    /// horizontal lane, gap outlines and labels on missing spans, the end anchor and goal island at the total distance.
    /// The start plaza ends at x = 0 and the goal plaza begins at x = D; neither adds measured distance.
    /// </summary>
    public sealed class SkyBridgeRouteBuilder : MonoBehaviour
    {
        public Transform laneOrigin;
        public SkyBridgeSpanPool pool;
        public Transform startAnchor;
        public Transform endAnchor;
        public Transform goalIsland;
        public Renderer[] accentRenderers = new Renderer[0];

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock block;

        public void Apply(IList<SkyBridgeSegmentData> segments, int fixCount, Color accent)
        {
            pool.HideAll();
            for (int i = 0; i < segments.Count && i < pool.Count; i++)
            {
                var s = segments[i];
                var view = pool[i];
                view.Layout((float)s.xStart, (float)s.length, accent);
                view.SetState(s.existing ? SkyBridgeSpanState.Intact : SkyBridgeSpanState.Missing, s.existing ? null : "Fix " + s.repairNumber + " of " + fixCount);
            }
            float total = segments.Count > 0 ? (float)segments[segments.Count - 1].xEnd : 0f;
            if (startAnchor != null) startAnchor.localPosition = Vector3.zero;
            if (endAnchor != null) endAnchor.localPosition = new Vector3(0f, 0f, total);
            if (goalIsland != null) goalIsland.localPosition = new Vector3(0f, 0f, total);
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var r in accentRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColor, accent);
                block.SetColor(EmissionColor, accent * 1.8f);
                r.SetPropertyBlock(block);
            }
        }

        public Vector3 WorldPoint(double x, float y = 0f)
        {
            return laneOrigin.TransformPoint(new Vector3(0f, y, (float)x));
        }
    }
}
