using TMPro;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// One grabbable symbol block. Kinematic rigidbody + box collider; held by at most one pointer; sits in at most one
    /// socket (the socket owns the claim). Unclaimed blocks glide back to their tray cell.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class EomSymbolBlock : MonoBehaviour
    {
        public EomTokenId token;
        public int instanceId;
        public TMP_Text[] labels = new TMP_Text[0];
        public Renderer body;
        public float returnSpeed = 3.5f;

        public Vector3 HomePosition { get; private set; }
        public Quaternion HomeRotation { get; private set; } = Quaternion.identity;
        public EomEquationSocket CurrentSocket { get; private set; }
        public int HeldBy { get; private set; } = -1;
        public bool Locked { get; private set; }
        public bool Returning { get; private set; }
        public int HomeReturns { get; private set; }
        public bool Interactable { get { return !Locked && isActiveAndEnabled; } }

        void Awake()
        {
            var rb = GetComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.None;
        }

        public void SetHome(Vector3 position, Quaternion rotation) { HomePosition = position; HomeRotation = rotation; }

        /// <summary>Starts a hold. Fails if locked or already held (prevents two-hand races). Leaves its socket.</summary>
        public bool BeginHold(int slot)
        {
            if (!Interactable || HeldBy >= 0) return false;
            HeldBy = slot;
            Returning = false;
            if (CurrentSocket != null) CurrentSocket.Release(this);
            return true;
        }

        public void MoveHeld(Vector3 position, Quaternion rotation)
        {
            if (HeldBy < 0) return;
            transform.SetPositionAndRotation(position, rotation);
        }

        public void EndHold() { HeldBy = -1; }

        /// <summary>Called by <see cref="EomEquationSocket.TryClaim"/> only.</summary>
        internal void AttachTo(EomEquationSocket socket)
        {
            CurrentSocket = socket;
            Returning = false;
            transform.SetPositionAndRotation(socket.transform.position, socket.transform.rotation);
        }

        internal void DetachFrom(EomEquationSocket socket) { if (CurrentSocket == socket) CurrentSocket = null; }

        public void ReturnHome(bool instant = false)
        {
            if (HeldBy >= 0) HeldBy = -1;
            if (CurrentSocket != null) CurrentSocket.Release(this);
            HomeReturns++;
            if (instant) { transform.SetPositionAndRotation(HomePosition, HomeRotation); Returning = false; }
            else Returning = true;
        }

        public bool AtHome { get { return CurrentSocket == null && HeldBy < 0 && (transform.position - HomePosition).sqrMagnitude < 1e-6f; } }

        public void SetLocked(bool on) { Locked = on; }

        public void SetLabel(string text) { foreach (var l in labels) if (l != null) l.text = text; }

        void Update()
        {
            if (!Returning) return;
            var p = Vector3.MoveTowards(transform.position, HomePosition, returnSpeed * Time.deltaTime);
            var r = Quaternion.RotateTowards(transform.rotation, HomeRotation, 720f * Time.deltaTime);
            transform.SetPositionAndRotation(p, r);
            if ((p - HomePosition).sqrMagnitude < 1e-6f) { transform.SetPositionAndRotation(HomePosition, HomeRotation); Returning = false; }
        }
    }
}