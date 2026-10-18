// MissedZone: under-belt chute at the belt end (z < 0.25). A parcel that runs off the belt tips in, is counted
// once as Missed (when a sorting round is running) and returns to the pool.
using UnityEngine;

namespace SpeedParcelSort
{
    public class MissedZone : MonoBehaviour
    {
        public Renderer lightStrip;
        public Color stripColor = new Color(1f, 0.1f, 0.1f);
        float flash;
        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public void Handle(Parcel p, ConveyorBelt belt)
        {
            p.rb.isKinematic = false;
            p.rb.useGravity = true;
            p.rb.linearVelocity = belt.transform.TransformDirection(new Vector3(0f, -0.3f, -Mathf.Max(0.2f, belt.speed)));
            p.rb.angularVelocity = belt.transform.TransformDirection(new Vector3(-3f, 0f, 0f));
            p.Resolve(ParcelState.Missed, 1.2f);
            if (!p.silent && GameManager.Instance) GameManager.Instance.ReportMissed(p, belt);
            flash = 0.6f;
        }

        void Update()
        {
            if (!lightStrip) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            flash = Mathf.Max(0f, flash - Time.deltaTime);
            float k = 0.6f + 2.5f * flash;
            lightStrip.GetPropertyBlock(mpb);
            mpb.SetColor(EmissionId, stripColor * k);
            lightStrip.SetPropertyBlock(mpb);
        }
    }
}