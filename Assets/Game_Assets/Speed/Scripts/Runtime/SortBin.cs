// SortBin: colour-coded bin. Its trigger (0.10 m below the mouth) counts a parcel once, when the parcel centre is inside
// and it is not held. Flashes its colour (correct) or red (wrong), bursts sparks and plays a 3D sound.
using UnityEngine;

namespace SpeedParcelSort
{
    public class SortBin : MonoBehaviour
    {
        public ParcelColor color;
        public bool acceptsAny;          // tutorial practice bin
        public string displayName = "BLUE";
        public BoxCollider trigger;
        public Renderer[] flashRenderers;
        public Transform mouth;          // aim point for the mouse hand / AutoPlayer
        public AudioSource source;

        float flashT;
        Color flashColor;
        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public bool Accepts(ParcelColor c) { return acceptsAny || c == color; }

        void OnTriggerStay(Collider other) { HandleContact(other); }

        public void HandleContact(Collider other)
        {
            var body = other.attachedRigidbody;
            if (body == null) return;
            var p = body.GetComponent<Parcel>();
            if (p == null || p.counted) return;
            if (p.state != ParcelState.Flying && p.state != ParcelState.Resting) return;
            if (!ContainsCentre(p.transform.position)) return;
            if (GameManager.Instance) GameManager.Instance.ReportBin(this, p);
        }

        public bool ContainsCentre(Vector3 world)
        {
            if (trigger == null) return false;
            Vector3 local = trigger.transform.InverseTransformPoint(world) - trigger.center;
            Vector3 h = trigger.size * 0.5f;
            return Mathf.Abs(local.x) <= h.x && Mathf.Abs(local.y) <= h.y && Mathf.Abs(local.z) <= h.z;
        }

        public void Flash(Color c)
        {
            flashColor = c;
            flashT = 0.4f;
        }

        void Update()
        {
            if (flashRenderers == null) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            if (flashT <= 0f) return;
            flashT -= Time.deltaTime;
            float k = Mathf.Clamp01(flashT / 0.4f);
            for (int i = 0; i < flashRenderers.Length; i++)
            {
                if (!flashRenderers[i]) continue;
                if (flashT <= 0f) { flashRenderers[i].SetPropertyBlock(null); continue; }
                flashRenderers[i].GetPropertyBlock(mpb);
                mpb.SetColor(EmissionId, flashColor * (2.2f * k));
                flashRenderers[i].SetPropertyBlock(mpb);
            }
        }
    }
}