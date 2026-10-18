// GloveHandPose: drives the VR hand model (Unity XR Hands sample meshes, skinned). Each finger has three bones with a
// curl axis computed by the builder from the bind pose (axis = finger direction x palm normal), so the index follows
// the trigger and the other fingers follow the grip: Open (0,0), Point (grip only), Grip (both). Also does the desktop
// "haptic" shake. (Class name kept from the first build so existing scene references stay valid.)
using UnityEngine;

namespace SpeedParcelSort
{
    public enum GlovePose { Open, Point, Grip }

    public class GloveHandPose : MonoBehaviour
    {
        [Tooltip("15 bones: thumb (metacarpal, proximal, distal), then index, middle, ring, little (proximal, intermediate, distal).")]
        public Transform[] bones = new Transform[15];
        [Tooltip("Curl axis of each bone in its own local space (bending toward the palm).")]
        public Vector3[] axes = new Vector3[15];
        public Transform shakeRoot;
        [Range(0, 1)] public float trigger;
        [Range(0, 1)] public float grip;
        public float smoothing = 18f;

        static readonly float[] MaxAngle = { 15f, 30f, 35f, 65f, 85f, 60f, 70f, 90f, 60f, 70f, 90f, 60f, 70f, 90f, 60f };
        float indexCurl, otherCurl, shakeT, shakeAmp;
        Quaternion[] rest;
        Vector3 shakeRest;

        void Awake() { CacheRest(); }

        void CacheRest()
        {
            if (rest != null && rest.Length == bones.Length) return;
            rest = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++) if (bones[i]) rest[i] = bones[i].localRotation;
            if (shakeRoot) shakeRest = shakeRoot.localPosition;
        }

        public void SetPose(GlovePose p)
        {
            switch (p)
            {
                case GlovePose.Open: trigger = 0f; grip = 0f; break;
                case GlovePose.Point: trigger = 0f; grip = 1f; break;
                default: trigger = 1f; grip = 1f; break;
            }
        }

        public void Shake(float amplitude, float duration)
        {
            shakeAmp = Mathf.Max(shakeAmp, amplitude);
            shakeT = Mathf.Max(shakeT, duration * 2.5f);
        }

        /// <summary>Snap the fingers to the current inputs (used by edit-mode reference renders).</summary>
        public void ApplyImmediate()
        {
            CacheRest();
            indexCurl = trigger; otherCurl = grip;
            ApplyCurls();
        }

        void Update()
        {
            float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            indexCurl = Mathf.Lerp(indexCurl, trigger, k);
            otherCurl = Mathf.Lerp(otherCurl, grip, k);
            ApplyCurls();
            if (shakeRoot)
            {
                if (shakeT > 0f)
                {
                    shakeT -= Time.deltaTime;
                    float a = shakeAmp * 0.008f;
                    shakeRoot.localPosition = shakeRest + new Vector3(Mathf.Sin(Time.time * 90f) * a, Mathf.Cos(Time.time * 77f) * a, 0f);
                }
                else { shakeRoot.localPosition = shakeRest; shakeAmp = 0f; }
            }
        }

        void ApplyCurls()
        {
            if (rest == null) CacheRest();
            for (int i = 0; i < bones.Length; i++)
            {
                if (!bones[i]) continue;
                int finger = i / 3;   // 0 thumb, 1 index, 2..4 others
                float c = finger == 1 ? indexCurl : (finger == 0 ? otherCurl * 0.8f : otherCurl);
                bones[i].localRotation = rest[i] * Quaternion.AngleAxis(c * MaxAngle[i], axes[i]);
            }
        }
    }
}