// PedestalButton: a chunky physical button on the yellow-black pedestal (START dome, RESTART, L1 speed keys).
// Poke or click presses it; the cap sinks 12 mm and a lit button pulses its emission.
using UnityEngine;

namespace SpeedParcelSort
{
    public class PedestalButton : PressableButton
    {
        public float speedValue = -1f;          // >= 0 for the Level 1 speed keys
        public Transform cap;
        public Renderer capRenderer;
        public Color litEmission = new Color(0.2f, 1f, 0.35f);
        public bool lit;
        Vector3 capRest;
        float down;
        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        protected override void Awake()
        {
            base.Awake();
            if (cap) capRest = cap.localPosition;
            mpb = new MaterialPropertyBlock();
        }

        protected override void OnPressed() { down = 0.15f; }

        protected override void Update()
        {
            base.Update();
            if (cap)
            {
                if (down > 0f) down -= Time.deltaTime;
                cap.localPosition = capRest + (down > 0f ? Vector3.down * 0.012f : Vector3.zero);
            }
            if (capRenderer)
            {
                float k = lit ? 0.55f + 0.45f * Mathf.Sin(Time.time * 5f) : (Selected ? 0.6f : 0f);
                if (glow) k = Mathf.Max(k, 0.5f + 0.5f * Mathf.Sin(Time.time * 7f));
                capRenderer.GetPropertyBlock(mpb);
                mpb.SetColor(EmissionId, litEmission * (k * 1.6f));
                capRenderer.SetPropertyBlock(mpb);
            }
        }
    }
}