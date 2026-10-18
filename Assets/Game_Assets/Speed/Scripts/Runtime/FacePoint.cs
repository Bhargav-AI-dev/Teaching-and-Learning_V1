// FacePoint: turns a world-space panel so its readable side faces the eye point (0, 1.6, 0).
using UnityEngine;

namespace SpeedParcelSort
{
    public class FacePoint : MonoBehaviour
    {
        public Vector3 eye = new Vector3(0f, 1.6f, 0f);
        public bool yawOnly;
        public bool applyOnEnable = true;

        void OnEnable() { if (applyOnEnable) Apply(); }

        public void Apply()
        {
            Vector3 d = transform.position - eye;
            if (yawOnly) d.y = 0f;
            if (d.sqrMagnitude < 1e-6f) return;
            transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }
    }
}