using UnityEngine;
using UnityEngine.InputSystem;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Free movement with the Quest thumbsticks so the learner can walk around and explore: the left stick walks where the
    /// head looks, the right stick snap-turns around the head. A step is only taken when there is floor under it at the
    /// current height (so the learner cannot walk off the deck) and nothing solid stands in the way at waist height. Stick
    /// clicks stay with EomXRInputBridge (recover blocks / recenter). Headset only; the desktop has its own controls.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public sealed class EomThumbstickLocomotion : MonoBehaviour
    {
        public Transform xrOrigin;
        public Transform head;
        public float speed = 1.5f;
        public float snapAngle = 45f;
        public float deadZone = 0.2f;
        /// <summary>Highest floor change a step may make (metres); larger means an edge or a wall.</summary>
        public float stepTolerance = 0.35f;
        public float bodyRadius = 0.22f;

        InputAction move, turn;
        bool turnLatch;
        readonly RaycastHit[] hits = new RaycastHit[16];

        void OnEnable()
        {
            move = Make("EomMove", "<XRController>{LeftHand}/thumbstick");
            turn = Make("EomTurn", "<XRController>{RightHand}/thumbstick");
        }

        static InputAction Make(string name, string binding)
        {
            var a = new InputAction(name, InputActionType.Value, binding, expectedControlType: "Vector2");
            a.Enable();
            return a;
        }

        void OnDisable()
        {
            foreach (var a in new[] { move, turn }) if (a != null) { a.Disable(); a.Dispose(); }
            move = turn = null;
        }

        void Update()
        {
            if (xrOrigin == null || head == null || !UnityEngine.XR.XRSettings.isDeviceActive) return;
            Vector2 m = move.ReadValue<Vector2>();
            if (m.magnitude > deadZone)
            {
                var forward = Flat(head.forward);
                var right = Vector3.Cross(Vector3.up, forward);
                var dir = Vector3.ClampMagnitude(forward * m.y + right * m.x, 1f);
                TryMove(dir * speed * Time.deltaTime);
            }
            float t = turn.ReadValue<Vector2>().x;
            if (!turnLatch && Mathf.Abs(t) > 0.7f)
            {
                xrOrigin.RotateAround(head.position, Vector3.up, Mathf.Sign(t) * snapAngle);
                turnLatch = true;
            }
            if (Mathf.Abs(t) < 0.3f) turnLatch = false;
        }

        /// <summary>Moves the rig by 'delta' when the body fits there and stands on floor at about the same height.</summary>
        public bool TryMove(Vector3 delta)
        {
            if (delta.sqrMagnitude < 1e-8f) return false;
            float floorY = xrOrigin.position.y;
            var feet = new Vector3(head.position.x, floorY, head.position.z);
            // anything solid at waist height in the way (the learner's own controllers and carried blocks do not count)
            int n = Physics.SphereCastNonAlloc(feet + Vector3.up * 0.9f, bodyRadius, delta.normalized, hits, delta.magnitude + 0.05f, ~0, QueryTriggerInteraction.Ignore);
            // (hits at distance 0 are things the body already touches: they must not stop it stepping away)
            for (int i = 0; i < n; i++) if (hits[i].distance > 0f && Solid(hits[i].collider)) return false;
            // floor under the new spot, no higher or lower than a small step
            var target = feet + delta;
            n = Physics.RaycastNonAlloc(target + Vector3.up * 1.2f, Vector3.down, hits, 1.2f + stepTolerance + 0.5f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
                if (Solid(hits[i].collider) && hits[i].point.y <= floorY + stepTolerance && hits[i].point.y > best) best = hits[i].point.y;
            if (float.IsNegativeInfinity(best) || Mathf.Abs(best - floorY) > stepTolerance) return false;
            xrOrigin.position += new Vector3(delta.x, best - floorY, delta.z);
            return true;
        }

        bool Solid(Collider c)
        {
            if (c == null || c.transform.IsChildOf(xrOrigin)) return false;
            // equation blocks are things to pick up, not walls (one dropped on the floor must not trap the learner)
            if (c.GetComponentInParent<EomSymbolBlock>() != null) return false;
            var body = c.attachedRigidbody;
            return body == null || body.isKinematic;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }
    }
}
