using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Applies a validated variant to the scene: builds its segments and motion model, resets the span pool, the
    /// collapse debris and the repair state, and exposes the current segment data. Refuses invalid rows (and logs
    /// why) instead of playing them.
    /// </summary>
    public sealed class SkyBridgeLevelDirector : MonoBehaviour
    {
        public SkyBridgeRouteBuilder routeBuilder;
        public SkyBridgeCollapseController collapse;

        public SkyBridgeLevelDefinition Level { get; private set; }
        public SkyBridgeVariantDefinition Variant { get; private set; }
        public SkyBridgeSegmentData[] Segments { get; private set; } = new SkyBridgeSegmentData[0];
        public SkyBridgeMotionModel Model { get; private set; }
        public bool[] Repaired { get; private set; } = new bool[0];

        public int RepairedCount
        {
            get { int n = 0; for (int i = 0; i < Segments.Length; i++) if (Segments[i].Missing && Repaired[i]) n++; return n; }
        }

        public List<string> Apply(SkyBridgeLevelDefinition level, SkyBridgeVariantDefinition variant, double maxSpeed)
        {
            var errors = SkyBridgeVariantValidator.Validate(variant, level, maxSpeed);
            if (errors.Count > 0)
            {
                foreach (var e in errors) Debug.LogError("[Sky Bridge] refused variant: " + e);
                return errors;
            }
            Level = level;
            Variant = variant;
            Segments = variant.BuildSegments();
            Model = new SkyBridgeMotionModel(Segments);
            Repaired = new bool[Segments.Length];
            if (collapse != null) collapse.ResetAll();
            if (routeBuilder != null) routeBuilder.Apply(Segments, level.fixCount, variant.accent);
            return errors;
        }

        public SkyBridgeSpanView Span(int index) => routeBuilder != null ? routeBuilder.pool[index] : null;
    }
}
