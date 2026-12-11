using UnityEngine;
using UnityEngine.XR;

namespace SpeedTimeGraphFree
{
    /// <summary>
    /// VR screen in front of the deck. With fixedInWorld (the default) it is placed when the headset tracks the head
    /// (same distance, height and tilt from the learner's real eyes as the builder laid it out from a 1.6 m eye), and
    /// then stays still in the world: it does not move with the head, only again when the eye height changes for good. Without fixedInWorld it hovers gently and, if the learner
    /// turns more than 55 degrees away for a second, glides round the head to sit in front of them again. On the
    /// desktop it stays where the builder placed it, keeping the 16:9 composition.
    /// </summary>
    public class FloatingScreen : MonoBehaviour
    {
        public Transform head;
        public float authoredYaw;                  // head yaw the screen was placed for (deck forward)
        public bool fixedInWorld = true;
        public float bobAmplitude = .012f, followAngle = 55, followSpeed = 1.8f;
        public float eyeHeight = 1.6f;             // eye height above the rig's floor the builder laid the screen out for
        public bool upright = true;                // stands straight up when placed in VR (false: tilts toward the eyes, like a desk)
        const float MinEyeHeight = .5f, ReplaceDrift = .25f, ReplaceDelay = 1.5f;   // metres above the floor, metres, seconds
        Vector3 pos0, offset0, offset, placedEye; Quaternion rot0, rot; float currentYaw, targetYaw, away; bool init, settled;

        void Init()
        {
            init = true; pos0 = transform.position; rot0 = transform.rotation;
            // Measured from the authored eye (rig floor + eyeHeight), not from wherever the head is this frame: the
            // headset may not track yet, and a seated learner's eyes are lower than a standing one's.
            offset0 = head ? pos0 - (Rig().position + Vector3.up * eyeHeight) : Vector3.zero;
            offset = offset0; rot = rot0;
            currentYaw = targetYaw = authoredYaw;
        }

        /// <summary>Where the builder placed the screen, from the authored eye, and its authored rotation.</summary>
        public Vector3 AuthoredOffset { get { if (!init) Init(); return offset0; } }
        public Quaternion AuthoredRotation { get { if (!init) Init(); return rot0; } }

        /// <summary>Moves a fixed screen to another place from the eyes (e.g. the centre slot when it is the only window).
        /// In VR the screen still faces the real eyes; on the desktop it takes the given rotation.</summary>
        public void MoveTo(Vector3 fromEye, Quaternion rotation)
        {
            if (!init) Init();
            if (!head || (fromEye - offset).sqrMagnitude < 1e-6f && Quaternion.Angle(rotation, rot) < .01f) return;
            offset = fromEye; rot = rotation; settled = false;
            if (!XRSettings.isDeviceActive) transform.SetPositionAndRotation(Rig().position + Vector3.up * eyeHeight + offset, rot);
        }

        /// <summary>The XR Origin (camera -> Camera Offset -> XR Origin): its position is the deck floor under the learner.</summary>
        Transform Rig() => head.parent && head.parent.parent ? head.parent.parent : head.parent ? head.parent : head;

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            if (!init) Init();
            if (fixedInWorld)
            {
                // Placed relative to the real eyes once the headset tracks the head, never from an untracked head at the
                // floor (the headset is often put on after the lesson starts). Placed again when the eyes settle at another
                // height for a moment: the learner sits down, stands up, or the headset is handed to someone else.
                if (!XRSettings.isDeviceActive || !head || head.position.y - Rig().position.y < MinEyeHeight) return;
                float drift = Mathf.Abs(head.position.y - placedEye.y);
                if (settled && drift < ReplaceDrift) { away = 0; return; }
                if (settled && (away += Time.unscaledDeltaTime) < ReplaceDelay) return;
                settled = true; away = 0; placedEye = head.position;
                // Faces the real eyes with no roll: upright screens stand straight up (no tilt), the others lean toward the eyes.
                var pos = head.position + offset; var look = pos - head.position;
                if (upright) look = Vector3.ProjectOnPlane(look, Vector3.up);
                transform.SetPositionAndRotation(pos, look.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(look, Vector3.up) : rot);
                return;
            }
            if (XRSettings.isDeviceActive && head)
            {
                float headYaw = head.eulerAngles.y;
                if (Mathf.Abs(Mathf.DeltaAngle(headYaw, currentYaw)) > followAngle) { away += Time.deltaTime; if (away > 1f) targetYaw = headYaw; }
                else away = 0;
                currentYaw = Mathf.LerpAngle(currentYaw, targetYaw, Time.deltaTime * followSpeed);
            }
            var turn = Quaternion.Euler(0, Mathf.DeltaAngle(authoredYaw, currentYaw), 0);
            var centre = head && XRSettings.isDeviceActive ? head.position : pos0 - offset0;
            var p = centre + turn * offset0 + Vector3.up * Mathf.Sin(Time.time * 1.1f) * bobAmplitude;
            transform.SetPositionAndRotation(p, turn * rot0);
        }
    }
}
