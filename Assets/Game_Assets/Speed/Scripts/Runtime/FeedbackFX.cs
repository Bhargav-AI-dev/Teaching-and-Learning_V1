// FeedbackFX: colour sparks (one shared particle system, <= 40 particles per burst) and the floating score text pool.
using UnityEngine;

namespace SpeedParcelSort
{
    public class FeedbackFX : MonoBehaviour
    {
        public static FeedbackFX Instance;
        public ParticleSystem sparks;
        public FloatingText[] texts;
        int next;

        void Awake() { Instance = this; }

        public void Sparks(Vector3 position, Color color, int count = 30)
        {
            if (!sparks) return;
            var ep = new ParticleSystem.EmitParams { position = position, startColor = color, applyShapeToPosition = true };
            sparks.Emit(ep, Mathf.Min(40, count));
        }

        public void Float(string text, Vector3 position, Color color)
        {
            if (texts == null || texts.Length == 0) return;
            var f = texts[next++ % texts.Length];
            if (f) f.Show(text, position, color);
        }
    }
}