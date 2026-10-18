using System;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation.Tests
{
    /// <summary>Shared in-memory data for the EditMode tests (never touches assets or PlayerPrefs).</summary>
    internal sealed class ArTestData : IDisposable
    {
        public readonly ArRocketMissionCatalog Catalog;
        public ArRocketMissionDefinition L1 { get { return Catalog.GetLevel(1); } }
        public ArRocketMissionDefinition L2 { get { return Catalog.GetLevel(2); } }
        public ArRocketMissionDefinition L3 { get { return Catalog.GetLevel(3); } }

        public ArTestData() { Catalog = ArMissionDefaults.CreateCatalog(); }

        public void Dispose()
        {
            foreach (var d in Catalog.levels)
            {
                foreach (var v in d.variants) UnityEngine.Object.DestroyImmediate(v);
                UnityEngine.Object.DestroyImmediate(d);
            }
            UnityEngine.Object.DestroyImmediate(Catalog);
        }

        public static ArRocketControlCommand Throttle(float t) { return new ArRocketControlCommand(t, 0f, 0f); }
        public static ArRocketControlCommand Brake(float b) { return new ArRocketControlCommand(0f, b, 0f); }

        /// <summary>Samples with explicit values for evaluator boundary tests.</summary>
        public static ArTelemetrySample S(double t, double d, double v, double a, double offset = 0.0, double tilt = 0.0)
        {
            return new ArTelemetrySample(t, d, v, a, 0f, ArMissionSegment.Idle, ArBandState.None, Vector3.zero, offset, tilt, "test");
        }
    }
}
