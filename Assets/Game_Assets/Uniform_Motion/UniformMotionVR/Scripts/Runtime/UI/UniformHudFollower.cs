using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>
    /// Places the interactive panels (objective, telemetry, prediction, evidence, popups, quiz...) in their designed layout
    /// around the eye. With fixedInWorld (the default) the layout is set in front of the player once, when the headset
    /// starts tracking, and then stays still in the world: it does not float after the head. Only when a popup opens
    /// while the player has walked or turned well away is the layout put back in front of them, at once. Without
    /// fixedInWorld the layout glides lazily after the head. The large title boards stay fixed over the range.
    /// </summary>
    [DefaultExecutionOrder(250)]
    public sealed class UniformHudFollower : MonoBehaviour
    {
        [SerializeField] internal Transform head;
        [SerializeField] internal Transform[] panels = new Transform[0];
        [SerializeField] internal bool fixedInWorld = true;
        [SerializeField] internal float angleThreshold = 40f;
        [SerializeField] internal float distanceThreshold = 0.75f;
        /// <summary>Fixed layout: a popup opening this far away (degrees / metres) brings the layout back in front.</summary>
        [SerializeField] internal float outOfViewAngle = 60f;
        [SerializeField] internal float outOfViewDistance = 1.5f;
        [SerializeField] internal float sharpness = 5f;

        Vector3[] localPos;
        Quaternion[] localRot;
        Vector3 framePos;
        float frameYaw;
        bool moving;
        bool initialised;
        bool settled;
        Vector3 startHeadLocal;
        float startTime;

        public float FrameYaw => frameYaw;
        public Vector3 FramePosition => framePos;

        void Init()
        {
            initialised = true;
            localPos = new Vector3[panels.Length];
            localRot = new Quaternion[panels.Length];
            // panels were laid out for the design frame (eye above the world origin, looking +Z)
            for (int i = 0; i < panels.Length; i++)
            {
                if (panels[i] == null) continue;
                localPos[i] = panels[i].position;
                localRot[i] = panels[i].rotation;
            }
            framePos = Vector3.zero;
            frameYaw = 0f;
            startTime = Time.unscaledTime;
            if (head != null) startHeadLocal = head.localPosition;
        }

        void HeadFrame(out Vector3 pos, out float yaw)
        {
            Vector3 h = head.position;
            pos = new Vector3(h.x, 0f, h.z);
            Vector3 f = head.forward;
            f.y = 0f;
            yaw = f.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(f).eulerAngles.y : frameYaw;
        }

        bool OutOfView()
        {
            HeadFrame(out Vector3 pos, out float yaw);
            return Mathf.Abs(Mathf.DeltaAngle(frameYaw, yaw)) > outOfViewAngle || (pos - framePos).magnitude > outOfViewDistance;
        }

        /// <summary>Bring the panels in front of the head now (instant) or with the usual glide. A fixed layout only
        /// moves (at once) when the player is looking or standing well away from it.</summary>
        public void Recenter(bool instant)
        {
            if (!initialised) Init();
            if (head == null) return;
            if (fixedInWorld)
            {
                if (settled && !OutOfView()) return;
                instant = true;
            }
            if (instant)
            {
                HeadFrame(out framePos, out frameYaw);
                moving = false;
                Apply();
            }
            else moving = true;
        }

        void LateUpdate()
        {
            if (head == null) return;
            if (!initialised) Init();
            if (fixedInWorld)
            {
                // put the layout in front of the player once the headset reports the real head pose (or after 3 s)
                if (!settled && ((head.localPosition - startHeadLocal).sqrMagnitude > 1e-6f || Time.unscaledTime - startTime > 3f))
                {
                    settled = true;
                    HeadFrame(out framePos, out frameYaw);
                    Apply();
                }
                return;
            }
            HeadFrame(out Vector3 pos, out float yaw);
            Vector3 d = pos - framePos;
            if (!moving && (Mathf.Abs(Mathf.DeltaAngle(frameYaw, yaw)) > angleThreshold || d.magnitude > distanceThreshold)) moving = true;
            if (!moving) return;
            float k = 1f - Mathf.Exp(-sharpness * Time.unscaledDeltaTime);
            framePos = Vector3.Lerp(framePos, pos, k);
            frameYaw = Mathf.LerpAngle(frameYaw, yaw, k);
            if (Mathf.Abs(Mathf.DeltaAngle(frameYaw, yaw)) < 0.5f && (pos - framePos).magnitude < 0.01f) moving = false;
            Apply();
        }

        void Apply()
        {
            Quaternion r = Quaternion.Euler(0f, frameYaw, 0f);
            for (int i = 0; i < panels.Length; i++)
            {
                if (panels[i] == null) continue;
                panels[i].SetPositionAndRotation(framePos + r * localPos[i], r * localRot[i]);
            }
        }
    }
}
