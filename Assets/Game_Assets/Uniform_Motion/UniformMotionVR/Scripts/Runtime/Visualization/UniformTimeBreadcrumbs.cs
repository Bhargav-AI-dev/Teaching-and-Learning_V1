using TMPro;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Equally spaced one-second evidence: translucent target footprints on the rail (0 s, 1 s, 2 s, 3 s ...)
    /// and small dots along the ball path. Positions always come from the analytic segment.</summary>
    public sealed class UniformTimeBreadcrumbs : MonoBehaviour
    {
        [SerializeField] internal UniformTargetView[] footprints = new UniformTargetView[0];
        [SerializeField] internal TextMeshPro[] footprintLabels = new TextMeshPro[0];
        [SerializeField] internal Transform[] dots = new Transform[0];
        [SerializeField] internal TextMeshPro[] dotLabels = new TextMeshPro[0];
        [SerializeField] internal Vector3 labelOffset = new Vector3(0f, -0.72f, -0.15f);

        static readonly string[] SecondLabels = { "0 s", "1 s", "2 s", "3 s", "4 s", "5 s", "6 s", "7 s", "8 s", "9 s" };

        public int FootprintCapacity => footprints.Length;
        public int VisibleFootprints { get; private set; }
        public int VisibleDots { get; private set; }

        public static string SecondsLabel(int k) { return k >= 0 && k < SecondLabels.Length ? SecondLabels[k] : k + " s"; }

        public void Clear()
        {
            for (int i = 0; i < footprints.Length; i++) { if (footprints[i] != null) footprints[i].SetState(UniformTargetVisualState.Hidden); if (footprintLabels[i] != null) footprintLabels[i].gameObject.SetActive(false); }
            for (int i = 0; i < dots.Length; i++) { if (dots[i] != null) dots[i].gameObject.SetActive(false); if (dotLabels[i] != null) dotLabels[i].gameObject.SetActive(false); }
            VisibleFootprints = 0;
            VisibleDots = 0;
        }

        /// <summary>Shows target footprints at p0 + v k for k = 0 .. floor(upTo), one per second.</summary>
        public void ShowFootprints(UniformMotionSegment segment, float upToSeconds, UniformTargetVisualState style)
        {
            int count = Mathf.Min(footprints.Length, Mathf.FloorToInt(upToSeconds + 1e-4f) + 1);
            for (int k = 0; k < footprints.Length; k++)
            {
                bool on = k < count;
                var f = footprints[k];
                if (f == null) continue;
                if (on)
                {
                    Vector3 p = segment.Origin + segment.Velocity * k;
                    f.transform.position = p;
                    f.SetState(style);
                    var l = footprintLabels[k];
                    if (l != null) { l.gameObject.SetActive(true); l.transform.position = p + labelOffset; l.text = SecondsLabel(k); }
                }
                else
                {
                    f.SetState(UniformTargetVisualState.Hidden);
                    if (footprintLabels[k] != null) footprintLabels[k].gameObject.SetActive(false);
                }
            }
            VisibleFootprints = count;
        }

        /// <summary>Dots along a ball path at each whole second (straight line, equal spacing |v| x 1 s).</summary>
        public void ShowDots(UniformMotionSegment segment, float upToSeconds)
        {
            int count = Mathf.Min(dots.Length, Mathf.FloorToInt(upToSeconds + 1e-4f) + 1);
            for (int k = 0; k < dots.Length; k++)
            {
                bool on = k < count && k > 0;
                if (dots[k] == null) continue;
                dots[k].gameObject.SetActive(on);
                if (dotLabels[k] != null) dotLabels[k].gameObject.SetActive(on);
                if (!on) continue;
                Vector3 p = segment.Origin + segment.Velocity * k;
                dots[k].position = p;
                if (dotLabels[k] != null) { dotLabels[k].transform.position = p + new Vector3(0f, 0.22f, 0f); dotLabels[k].text = SecondsLabel(k); }
            }
            VisibleDots = Mathf.Max(0, count - 1);
        }

        public Vector3 FootprintPosition(int k) { return footprints[k].transform.position; }
    }
}