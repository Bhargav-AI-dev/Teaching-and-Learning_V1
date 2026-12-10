using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// One validated bridge layout of a level (§10 table): equal span durations, the ordered span distances, which
    /// spans start intact (1-based) and the accent colour. Speeds are derived as distance / duration.
    /// </summary>
    [CreateAssetMenu(menuName = "Sky Bridge/Variant", fileName = "SkyBridgeVariant")]
    public sealed class SkyBridgeVariantDefinition : ScriptableObject
    {
        public string variantId = "L1-A";
        public int levelNumber = 1;
        [Min(0.01f)] public float spanDuration = 5f;
        public float[] distances = { 2f, 3f, 5f };
        [Tooltip("1-based indices of spans that are intact at the start; all others are missing links.")]
        public int[] existingSpans = { 1 };
        public Color accent = new Color(0.25f, 0.85f, 1f);
        public string accentName = "Cyan";

        public int SpanCount => distances != null ? distances.Length : 0;

        public bool IsExisting(int index) => existingSpans != null && Array.IndexOf(existingSpans, index + 1) >= 0;

        public int MissingCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < SpanCount; i++) if (!IsExisting(i)) n++;
                return n;
            }
        }

        public double TotalDistance
        {
            get { double s = 0; for (int i = 0; i < SpanCount; i++) s += distances[i]; return s; }
        }

        public double TotalTime => (double)spanDuration * SpanCount;

        /// <summary>The analytical segments for an attempt: cumulative positions and times from the data alone.</summary>
        public SkyBridgeSegmentData[] BuildSegments()
        {
            var list = new List<SkyBridgeSegmentData>(SpanCount);
            double x = 0, t = 0;
            int repair = 0;
            for (int i = 0; i < SpanCount; i++)
            {
                bool existing = IsExisting(i);
                if (!existing) repair++;
                var s = new SkyBridgeSegmentData(i, distances[i], spanDuration, x, t, existing, existing ? 0 : repair);
                list.Add(s);
                x = s.xEnd;
                t = s.tEnd;
            }
            return list.ToArray();
        }
    }
}
