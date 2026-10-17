using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    public enum UniformBallState { Racked, Held, Socketed, Flying, Finished, Hidden }

    /// <summary>Ball whose assessed flight is a straight constant-velocity segment on the shared clock. The physical
    /// hand only carries it to the launcher; any release velocity is discarded.</summary>
    public sealed class UniformGuidedBall : MonoBehaviour
    {
        [SerializeField] internal UniformMotionBody body;
        [SerializeField] internal Rigidbody rigid;
        [SerializeField] internal Transform spinVisual;
        [SerializeField] internal TrailRenderer trail;
        [SerializeField] internal UniformMotionLevelId level;
        [SerializeField] internal float radius = 0.1f;
        [SerializeField] internal Collider grabCollider;
        [Tooltip("Seconds the ball takes to glide into a hand, the launcher or its rack cup (presentation only).")]
        [SerializeField] internal float settleSeconds = 0.2f;

        bool settling;
        float settleT;
        Vector3 settleFromPos;
        Quaternion settleFromRot;

        UniformBallState state = UniformBallState.Racked;
        Transform flightParent;

        public UniformBallState State => state;
        public UniformMotionLevelId Level => level;
        public float Radius => radius;
        public UniformMotionBody Body => body;
        public Vector3 Position => transform.position;

        void Awake() { flightParent = transform.parent; DiscardVelocity(); }

        /// <summary>Zeroes any physical velocity (XR release, collisions) so it cannot affect the guided flight.</summary>
        public void DiscardVelocity()
        {
            if (rigid == null) return;
            if (!rigid.isKinematic)
            {
                rigid.linearVelocity = Vector3.zero;
                rigid.angularVelocity = Vector3.zero;
            }
            rigid.isKinematic = true;
            rigid.useGravity = false;
        }

        public void SetFlightParent(Transform parent) { flightParent = parent; }

        public void AttachTo(Transform anchor, UniformBallState newState)
        {
            DiscardVelocity();
            body.Halt();
            bool wasVisible = gameObject.activeInHierarchy;
            gameObject.SetActive(true);
            if (wasVisible && settleSeconds > 0f)
            {
                // glide from where it is now into the anchor (hand, launcher socket or rack cup)
                transform.SetParent(anchor, true);
                settleFromPos = transform.localPosition;
                settleFromRot = transform.localRotation;
                settleT = 0f;
                settling = settleFromPos.sqrMagnitude > 1e-6f;
                if (!settling) transform.localRotation = Quaternion.identity;
            }
            else
            {
                settling = false;
                transform.SetParent(anchor, false);
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
            }
            state = newState;
            if (trail != null) { trail.emitting = false; trail.Clear(); }
        }

        public void Launch(UniformMotionSegment segment)
        {
            DiscardVelocity();
            settling = false;
            transform.SetParent(flightParent, true);
            body.Begin(segment);
            state = UniformBallState.Flying;
            if (trail != null) { trail.Clear(); trail.emitting = true; }
        }

        public bool IsSettling => settling;

        void Update()
        {
            if (!settling) return;
            settleT += Time.deltaTime / Mathf.Max(0.01f, settleSeconds);
            float t = Mathf.Clamp01(settleT);
            float e = t * t * (3f - 2f * t);
            transform.localPosition = Vector3.LerpUnclamped(settleFromPos, Vector3.zero, e);
            transform.localRotation = Quaternion.Slerp(settleFromRot, Quaternion.identity, e);
            if (t >= 1f) settling = false;
        }

        public void ApplyTime(float time)
        {
            if (state != UniformBallState.Flying) return;
            body.ApplyTime(time);
            // Visual spin only: rotates the mesh child, never the translation.
            if (spinVisual != null)
            {
                Vector3 v = body.Segment.Velocity;
                if (v.sqrMagnitude > 1e-6f)
                {
                    Vector3 axis = Vector3.Cross(Vector3.up, v.normalized);
                    float angle = body.Segment.Elapsed(time) * v.magnitude / Mathf.Max(0.01f, radius) * Mathf.Rad2Deg;
                    spinVisual.localRotation = Quaternion.AngleAxis(angle, transform.InverseTransformDirection(axis));
                }
            }
        }

        /// <summary>Stops the ball where it is (inelastic stick on a hit; no bounce).</summary>
        public void Finish(Vector3 at, Transform stickTo)
        {
            settling = false;
            body.Place(at);
            if (stickTo != null) transform.SetParent(stickTo, true);
            state = UniformBallState.Finished;
            if (trail != null) trail.emitting = false;
        }

        public void HideBall()
        {
            settling = false;
            body.Halt();
            state = UniformBallState.Hidden;
            if (trail != null) { trail.emitting = false; trail.Clear(); }
            transform.SetParent(flightParent, true);
            gameObject.SetActive(false);
        }
    }
}