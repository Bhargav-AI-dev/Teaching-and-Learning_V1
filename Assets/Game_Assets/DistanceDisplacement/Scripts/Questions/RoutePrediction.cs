using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>
    /// Level 1 "observe": each path glows its own colour once the learner has looked at it for 0.6 s.
    /// Also stores the locked prediction.
    /// </summary>
    public sealed class RoutePrediction : MonoBehaviour
    {
        public DDPath[] paths = new DDPath[3];
        public Color[] colors = new Color[3];
        public Transform head;
        public float gazeSeconds = 0.6f;
        public float gazeAngle = 7f;
        public bool observing;
        public int predicted = -1;
        readonly float[] gaze = new float[3];
        readonly float[] glowUntil = new float[3];
        readonly bool[] observed = new bool[3];

        public bool AllObserved => observed[0] && observed[1] && observed[2];
        public int ObservedCount => (observed[0] ? 1 : 0) + (observed[1] ? 1 : 0) + (observed[2] ? 1 : 0);

        public void BeginObserve()
        {
            for (int i = 0; i < 3; i++) { gaze[i] = 0f; glowUntil[i] = 0f; observed[i] = false; }
            predicted = -1;
            observing = true;
        }

        public void StopObserve()
        {
            observing = false;
            for (int i = 0; i < 3; i++) if (paths[i] != null) paths[i].SetGlow(Color.clear);
        }

        /// <summary>Smallest angle (degrees) between the gaze and any point of the path.</summary>
        public float GazeAngle(int i)
        {
            if (head == null || paths[i] == null) return 180f;
            float best = 180f;
            var path = paths[i];
            for (float s = 1.5f; s < path.Length - 1f; s += 0.75f)
            {
                var to = path.PointAt(s) + Vector3.up * 0.05f - head.position;
                best = Mathf.Min(best, Vector3.Angle(head.forward, to));
            }
            return best;
        }

        void Update()
        {
            if (!observing) return;
            int looked = -1; float bestAngle = gazeAngle;
            for (int i = 0; i < 3; i++)
            {
                float a = GazeAngle(i);
                if (a < bestAngle) { bestAngle = a; looked = i; }
            }
            for (int i = 0; i < 3; i++)
            {
                gaze[i] = i == looked ? gaze[i] + Time.deltaTime : 0f;
                if (gaze[i] >= gazeSeconds)
                {
                    glowUntil[i] = Time.time + 1.5f;
                    if (!observed[i]) { observed[i] = true; Debug.Log("[DD] Observed path " + paths[i].letter); }
                }
                if (paths[i] == null) continue;
                float k = glowUntil[i] > Time.time ? 0.55f + 0.25f * Mathf.Sin(Time.time * 5f) : 0f;
                paths[i].SetGlow(new Color(colors[i].r, colors[i].g, colors[i].b, k));
            }
        }

        /// <summary>Desktop/test helper: mark a path as looked at.</summary>
        public void MarkObserved(int i) { observed[i] = true; glowUntil[i] = Time.time + 1.5f; }
    }
}
