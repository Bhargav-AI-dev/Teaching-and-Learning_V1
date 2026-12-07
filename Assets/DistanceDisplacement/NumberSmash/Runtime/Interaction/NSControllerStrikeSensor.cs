using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using TrackedPoseDriver = UnityEngine.InputSystem.XR.TrackedPoseDriver;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Small sphere at the tracked controller tip (the "smash pad"). Every frame it overlaps and sweeps (previous to current tip)
    /// against window trigger volumes so fast taps cannot tunnel. A contact is reported only when it begins (contact must be released
    /// to rearm). Intent is measured from controller motion RELATIVE TO THE RIG, so locomotion carrying a still controller into the
    /// glass is not a strike. No raycast is ever used for impact.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class NSControllerStrikeSensor : MonoBehaviour
    {
        const int SampleCount = 16;

        public bool isLeft;
        [Tooltip("XR Origin root: motion of the rig is subtracted when measuring intent.")]
        public Transform rigRoot;
        public NSGameManager manager;
        [Range(0.04f, 0.12f)] public float radius = 0.09f;
        [Tooltip("Local tip offset along the controller's forward axis (m).")]
        public float tipOffset = 0.06f;
        [Tooltip("Extra reach of the padded tip while grip is held (total stays under 0.2 m).")]
        public float gripExtension = 0.08f;
        [Tooltip("Layers holding window colliders (built-in Ignore Raycast layer, so UI rays never hit them).")]
        public LayerMask glassMask = 1 << 2;
        [Tooltip("Seconds of recent motion inspected for a deliberate reach.")]
        public float intentWindow = 0.25f;
        [Tooltip("Controller pose unchanged for this long counts as stale tracking.")]
        public float staleAfter = 0.75f;
        public Transform padVisual;
        public HapticImpulsePlayer hapticPlayer;
        public TrackedPoseDriver poseDriver;

        readonly Collider[] overlapBuffer = new Collider[8];
        readonly RaycastHit[] castBuffer = new RaycastHit[8];
        List<NSNumberGlass> current = new List<NSNumberGlass>(8);
        List<NSNumberGlass> previous = new List<NSNumberGlass>(8);
        readonly Vector3[] velocity = new Vector3[SampleCount];
        readonly float[] sampleTime = new float[SampleCount];
        int sampleIndex;
        Vector3 prevWorld, prevLocal, staleRef;
        bool hasPrev;
        float lastPoseChange = -100f;
        InputAction gripAction;
        bool strikeEnabled = true;

        /// <summary>Set by handedness options and game state.</summary>
        public bool StrikeEnabled
        {
            get { return strikeEnabled; }
            set
            {
                strikeEnabled = value;
                if (!value) { previous.Clear(); current.Clear(); }
            }
        }

        /// <summary>
        /// The controller reports tracking and is not parked at the rig origin (an untracked controller sits at local (0,0,0),
        /// right in front of the camera). The pad is only shown, and contacts only detected, while this is true.
        /// </summary>
        public bool PoseValid
        {
            get
            {
                var controller = transform.parent != null ? transform.parent : transform;
                if (controller.localPosition.sqrMagnitude < 0.03f * 0.03f) return false;
                if (poseDriver != null)
                {
                    var state = poseDriver.trackingStateInput.action;
                    if (state != null && state.enabled && state.controls.Count > 0 && (state.ReadValue<int>() & 1) == 0) return false;
                }
                return true;
            }
        }

        /// <summary>True when the pad is visible and the sensor can strike this frame.</summary>
        public bool Active { get; private set; }

        public Vector3 TipPosition
        {
            get
            {
                float extra = gripAction != null && gripAction.IsPressed() ? gripExtension : 0f;
                return transform.TransformPoint(new Vector3(0f, 0f, tipOffset + extra));
            }
        }

        /// <summary>True while the controller reports position/rotation tracking and its pose keeps updating.</summary>
        public bool IsTracked
        {
            get
            {
                bool fresh = Time.time - lastPoseChange <= staleAfter;
                if (!PoseValid) return false;
                if (poseDriver == null) return fresh;
                var state = poseDriver.trackingStateInput.action;
                if (state != null && state.enabled && state.controls.Count > 0)
                    return fresh && (state.ReadValue<int>() & 3) != 0;
                return fresh;
            }
        }

        void Awake()
        {
            if (poseDriver == null) poseDriver = GetComponentInParent<TrackedPoseDriver>();
            if (hapticPlayer == null) hapticPlayer = GetComponentInParent<HapticImpulsePlayer>();
        }

        void OnEnable()
        {
            if (gripAction == null)
            {
                string hand = isLeft ? "{LeftHand}" : "{RightHand}";
                gripAction = new InputAction("NS Grip " + (isLeft ? "L" : "R"), InputActionType.Button);
                gripAction.AddBinding("<XRController>" + hand + "/{GripButton}");
            }
            gripAction.Enable();
            hasPrev = false;
        }

        void OnDisable()
        {
            if (gripAction != null) gripAction.Disable();
            previous.Clear();
            current.Clear();
        }

        void OnDestroy()
        {
            if (gripAction != null) { gripAction.Dispose(); gripAction = null; }
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 tip = TipPosition;
            Transform rig = rigRoot != null ? rigRoot : transform.root;
            Vector3 local = rig.InverseTransformPoint(tip);

            if ((local - staleRef).sqrMagnitude > 1e-10f) { staleRef = local; lastPoseChange = Time.time; }

            if (hasPrev && dt > 1e-5f)
            {
                // local-space change = hand motion only (rig translation and snap turns are removed)
                Vector3 rel = rig.TransformDirection((local - prevLocal) / dt);
                velocity[sampleIndex] = rel;
                sampleTime[sampleIndex] = Time.time;
                sampleIndex = (sampleIndex + 1) % SampleCount;
            }

            bool active = strikeEnabled && PoseValid;
            if (padVisual != null)
            {
                if (padVisual.gameObject.activeSelf != active) padVisual.gameObject.SetActive(active);
                padVisual.position = tip;
            }
            Active = active;

            current.Clear();
            if (active && manager != null)
            {
                int n = Physics.OverlapSphereNonAlloc(tip, radius, overlapBuffer, glassMask, QueryTriggerInteraction.Collide);
                for (int i = 0; i < n; i++) Add(overlapBuffer[i]);
                if (hasPrev)
                {
                    Vector3 d = tip - prevWorld;
                    float len = d.magnitude;
                    if (len > 1e-4f && len < 2f)
                    {
                        int m = Physics.SphereCastNonAlloc(prevWorld, radius, d / len, castBuffer, len, glassMask, QueryTriggerInteraction.Collide);
                        for (int i = 0; i < m; i++) Add(castBuffer[i].collider);
                    }
                }
                for (int i = 0; i < current.Count; i++)
                {
                    var g = current[i];
                    if (previous.Contains(g)) continue;   // still touching: not rearmed, no new report
                    manager.ReportContact(this, g, PunchSpeedAlong(g.FaceNormal));
                }
            }

            var swap = previous; previous = current; current = swap;
            prevWorld = tip;
            prevLocal = local;
            hasPrev = true;
        }

        void Add(Collider c)
        {
            if (c == null) return;
            var g = c.GetComponentInParent<NSNumberGlass>();
            if (g == null || g.IsBroken || current.Contains(g)) return;
            current.Add(g);
        }

        /// <summary>Peak rig-relative speed toward the given direction over the recent window (m/s).</summary>
        public float ApproachSpeedToward(Vector3 towardGlass)
        {
            if (towardGlass.sqrMagnitude < 1e-8f) return 0f;
            Vector3 dir = towardGlass.normalized;
            float best = 0f;
            float now = Time.time;
            for (int i = 0; i < SampleCount; i++)
            {
                if (now - sampleTime[i] > intentWindow) continue;
                float s = Vector3.Dot(velocity[i], dir);
                if (s > best) best = s;
            }
            return best;
        }

        /// <summary>
        /// PUNCH speed (m/s): fist velocity relative to the rig (locomotion and snap turns removed) projected on the glass normal
        /// (into the glass), taking the peak of the last <paramref name="frames"/> tracked frames.
        /// </summary>
        public float PunchSpeedAlong(Vector3 intoGlass, int frames = 3)
        {
            if (intoGlass.sqrMagnitude < 1e-8f) return 0f;
            Vector3 n = intoGlass.normalized;
            float best = 0f;
            float now = Time.time;
            for (int k = 1; k <= frames && k <= SampleCount; k++)
            {
                int i = (sampleIndex - k + SampleCount) % SampleCount;
                if (now - sampleTime[i] > 0.15f) continue;
                float sp = Vector3.Dot(velocity[i], n);
                if (sp > best) best = sp;
            }
            return best;
        }

        /// <summary>Forgets motion history (after a reset or fade) so a fresh reach is required.</summary>
        public void ClearHistory()
        {
            for (int i = 0; i < SampleCount; i++) { velocity[i] = Vector3.zero; sampleTime[i] = -100f; }
            hasPrev = false;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.TransformPoint(new Vector3(0f, 0f, tipOffset)), radius);
        }
    }
}
