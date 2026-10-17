using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>
    /// Keeps the interactive panels (objective, telemetry, prediction, evidence, popups, quiz...) usable from anywhere:
    /// they keep their designed layout around the eye, and when the player walks or turns away the whole layout
    /// glides (lazily, comfortably) back in front of the head. The large title boards stay fixed over the range.
    /// </summary>
    [DefaultExecutionOrder(250)]
    public sealed class UniformHudFollower : MonoBehaviour
    {
        [SerializeField] internal Transform head;
        [SerializeField] internal Transform[] panels = new Transform[0];
        [SerializeField] internal float angleThreshold = 40f;
        [SerializeField] internal float distanceThreshold = 0.75f;
        [SerializeField] internal float sharpness = 5f;

        Vector3[] localPos;
        Quaternion[] localRot;
        Vector3 framePos;
        float frameYaw;
        bool moving;
        bool initialised;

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
        }

        void HeadFrame(out Vector3 pos, out float yaw)
        {
            Vector3 h = head.position;
            pos = new Vector3(h.x, 0f, h.z);
            Vector3 f = head.forward;
            f.y = 0f;
            yaw = f.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(f).eulerAngles.y : frameYaw;
        }

        /// <summary>Bring the panels in front of the head now (instant) or with the usual glide.</summary>
        public void Recenter(bool instant)
        {
            if (!initialised) Init();
            if (head == null) return;
            if (instant)
            {
                HeadFrame(out framePos, out frameYaw);
                Apply();
            }
            else moving = true;
        }

        void LateUpdate()
        {
            if (head == null) return;
            if (!initialised) Init();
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