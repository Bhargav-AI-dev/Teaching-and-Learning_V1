using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Small floating robot guide near the How-to-play board: bobs, slowly turns to face the player, blinks. Decorative only.</summary>
    public sealed class NSMascot : MonoBehaviour
    {
        public Transform viewer;
        public Transform body;
        public Transform[] eyes;
        public Transform antennaTip;
        public float bobAmplitude = 0.08f;
        public float bobSpeed = 1.3f;
        public float turnSpeed = 2f;

        Vector3 rest;
        Vector3[] eyeScale;
        float nextBlink;

        void Awake()
        {
            rest = transform.localPosition;
            if (eyes != null)
            {
                eyeScale = new Vector3[eyes.Length];
                for (int i = 0; i < eyes.Length; i++) if (eyes[i] != null) eyeScale[i] = eyes[i].localScale;
            }
            nextBlink = Time.time + 2f;
        }

        void Update()
        {
            transform.localPosition = rest + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobAmplitude);
            if (viewer != null)
            {
                var d = viewer.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d, Vector3.up), 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
            }
            if (body != null) body.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.9f) * 6f, 0f, Mathf.Sin(Time.time * 0.7f) * 4f);
            if (antennaTip != null) antennaTip.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(Time.time * 3f));
            if (eyes != null && eyeScale != null)
            {
                bool closed = Time.time > nextBlink && Time.time < nextBlink + 0.12f;
                if (Time.time > nextBlink + 0.12f) nextBlink = Time.time + 2.5f + Random.value * 3f;
                for (int i = 0; i < eyes.Length; i++)
                    if (eyes[i] != null) eyes[i].localScale = closed ? new Vector3(eyeScale[i].x, eyeScale[i].y * 0.1f, eyeScale[i].z) : eyeScale[i];
            }
        }
    }
}
