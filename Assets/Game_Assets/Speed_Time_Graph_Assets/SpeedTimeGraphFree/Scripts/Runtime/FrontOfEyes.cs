using UnityEngine;
using UnityEngine.XR;

namespace SpeedTimeGraphFree
{
    /// <summary>
    /// A card the learner must answer (popup, question card, review card): in VR it opens straight in front of the eyes,
    /// upright and facing them, every time it is shown, and moves there again if the eyes settle at another height
    /// (headset put on late, learner sits down or stands up). On the desktop it stays where the builder placed it.
    /// </summary>
    public class FrontOfEyes : MonoBehaviour
    {
        public float distance = 1.3f;   // metres in front of the eyes
        public float drop = .1f;        // metres the card's centre sits below eye level
        const float MinEyeHeight = .5f, ReplaceDrift = .25f;
        bool placed; float placedEyeY;

        void OnEnable() { placed = false; Place(); }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (!placed || (cam && Mathf.Abs(cam.transform.position.y - placedEyeY) > ReplaceDrift)) Place();
        }

        public void Place()
        {
            placed = false;
            if (!Application.isPlaying || !XRSettings.isDeviceActive) return;
            var cam = Camera.main;
            if (!cam) return;
            var head = cam.transform;
            var rig = head.parent && head.parent.parent ? head.parent.parent : head.parent;
            if (rig && head.position.y - rig.position.y < MinEyeHeight) return;   // head not tracked yet: LateUpdate retries
            var flat = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (flat.sqrMagnitude < 1e-4f) return;
            flat.Normalize();
            transform.SetPositionAndRotation(head.position + flat * distance + Vector3.down * drop, Quaternion.LookRotation(flat, Vector3.up));
            placed = true; placedEyeY = head.position.y;
        }
    }
}
