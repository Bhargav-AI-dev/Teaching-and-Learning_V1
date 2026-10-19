using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Pooled fading beam lines (no physics bullets, no per-shot allocation).</summary>
    public sealed class EomShotFeedbackPool : MonoBehaviour
    {
        public LineRenderer[] lines = new LineRenderer[0];
        public float life = 0.25f;
        readonly float[] age = new float[16];
        int next;
        public int Shown { get; private set; }

        public void Show(Vector3 from, Vector3 to, Color c)
        {
            if (lines.Length == 0) return;
            var l = lines[next];
            age[next] = life;
            next = (next + 1) % lines.Length;
            l.positionCount = 2;
            l.SetPosition(0, from); l.SetPosition(1, to);
            l.startColor = c; l.endColor = c;
            l.enabled = true;
            Shown++;
        }

        void Update()
        {
            for (int i = 0; i < lines.Length && i < age.Length; i++)
            {
                if (lines[i] == null || !lines[i].enabled) continue;
                age[i] -= Time.deltaTime;
                if (age[i] <= 0f) { lines[i].enabled = false; continue; }
                float a = age[i] / life;
                var c = lines[i].startColor; c.a = a;
                lines[i].startColor = c; lines[i].endColor = c;
            }
        }
    }
}