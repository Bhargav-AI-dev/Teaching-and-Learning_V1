using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// The recorded intervals as horizontal bars on one common scale (bar length ∝ distance), each labelled with its
    /// duration, time endpoints and distance, plus the equal-distance comparison: two equal strips with different
    /// travel times.
    /// </summary>
    public sealed class SkyBridgeEvidenceView : MonoBehaviour
    {
        public RectTransform[] bars = new RectTransform[6];
        public TMP_Text[] barLabels = new TMP_Text[6];
        public float maxBarWidth = 520f;
        public RectTransform compareA, compareB;
        public TMP_Text compareLabelA, compareLabelB, compareTitle;

        public void Show(IReadOnlyList<SkyBridgeIntervalSample> samples, Color accent)
        {
            double longest = 0;
            foreach (var s in samples) if (s.Distance > longest) longest = s.Distance;
            for (int i = 0; i < bars.Length; i++)
            {
                bool used = i < samples.Count;
                if (bars[i] != null) bars[i].gameObject.SetActive(used);
                if (barLabels[i] != null) barLabels[i].gameObject.SetActive(used);
                if (!used) continue;
                var s = samples[i];
                float w = longest > 0 ? (float)(maxBarWidth * s.Distance / longest) : 0f;
                bars[i].sizeDelta = new Vector2(Mathf.Max(6f, w), bars[i].sizeDelta.y);
                var img = bars[i].GetComponent<Image>();
                if (img != null) img.color = Color.Lerp(accent, Color.white, i % 2 == 0 ? 0f : 0.25f);
                barLabels[i].text = SkyBridgeMath.Format(s.tStart) + "–" + SkyBridgeMath.Format(s.tEnd) + " s   (" + SkyBridgeMath.Format(s.Duration) +
                                    " s)   <b>" + SkyBridgeMath.Format(s.Distance) + " m</b>";
            }
        }

        /// <summary>Equal distance d at two different interval speeds: travel times d / v.</summary>
        public void ShowComparison(double distance, double slowSpeed, double fastSpeed)
        {
            bool on = distance > 0 && slowSpeed > 0 && fastSpeed > slowSpeed;
            foreach (var c in new Component[] { compareA, compareB, compareLabelA, compareLabelB, compareTitle })
                if (c != null) c.gameObject.SetActive(on);
            if (!on) return;
            compareTitle.text = "Equal distances, unequal times: " + SkyBridgeMath.Format(distance) + " m";
            compareLabelA.text = "at " + SkyBridgeMath.Format(slowSpeed) + " m/s takes <b>" + SkyBridgeMath.Format(distance / slowSpeed) + " s</b>";
            compareLabelB.text = "at " + SkyBridgeMath.Format(fastSpeed) + " m/s takes <b>" + SkyBridgeMath.Format(distance / fastSpeed) + " s</b>";
        }
    }
}
