// Parcel: one coloured box. Holds its state (OnBelt -> Held -> Flying -> Sorted/WrongBin/Missed/Dropped),
// its belt anchor (joinZ, joinD) for exact time-based motion, the floor-rest timer and the "about to fall" pulse.
using UnityEngine;

namespace SpeedParcelSort
{
    public enum ParcelState { Pooled, OnBelt, Held, Flying, Sorted, WrongBin, Missed, Dropped, Resting }

    [RequireComponent(typeof(Rigidbody))]
    public class Parcel : MonoBehaviour
    {
        public ParcelColor color;
        public int beltId = -1;
        public ParcelState state = ParcelState.Pooled;
        public float spawnTime;
        public int value = 10;
        public Rigidbody rb;
        public MeshRenderer body;
        public GameObject outline;

        [System.NonSerialized] public ParcelPool pool;
        [System.NonSerialized] public ConveyorBelt belt;
        [System.NonSerialized] public ConveyorBelt originBelt;
        [System.NonSerialized] public float originSpeed;
        [System.NonSerialized] public double joinZ, joinD;
        [System.NonSerialized] public bool counted;
        [System.NonSerialized] public bool silent;      // no scoring (Level 1 explore, challenge, tutorial)
        [System.NonSerialized] public bool isTest;      // Level 1 challenge parcel
        [System.NonSerialized] public bool practice;    // tutorial parcel (always grabbable)
        [System.NonSerialized] public int lastHand = -1;
        [System.NonSerialized] public Object lastInteractor;

        float restTimer, stateTimer;
        bool onFloor;
        MaterialPropertyBlock mpb;
        bool pulseOn;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public bool IsHeld { get { return state == ParcelState.Held; } }

        public bool CanGrab
        {
            get
            {
                if (state == ParcelState.Flying || state == ParcelState.Resting) return true;
                if (state == ParcelState.OnBelt && belt != null) return belt.LocalZ(this) <= BeltKinematics.GrabZoneMax + 0.001;
                return false;
            }
        }

        void Awake()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            mpb = new MaterialPropertyBlock();
        }

        public void ResetForSpawn()
        {
            counted = false; silent = false; isTest = false; practice = false; onFloor = false;
            lastHand = -1; lastInteractor = null; restTimer = 0; stateTimer = 0;
            belt = null; originBelt = null; beltId = -1;
            if (outline) outline.SetActive(false);
            SetPulse(false);
        }

        public void BeginHold(int hand, bool physicsDriven, Object interactor = null)
        {
            if (belt != null) belt.Detach(this);
            state = ParcelState.Held;
            lastHand = hand;
            lastInteractor = interactor;
            restTimer = 0;
            rb.isKinematic = !physicsDriven;
            rb.useGravity = true;
            SetPulse(false);
            if (GameManager.Instance) GameManager.Instance.OnParcelGrabbed(this, hand);
        }

        public void Release(Vector3 velocity, bool applyVelocity)
        {
            if (state != ParcelState.Held) return;
            state = ParcelState.Flying;
            restTimer = 0;
            rb.isKinematic = false;
            rb.useGravity = true;
            if (applyVelocity)
            {
                rb.linearVelocity = velocity;
                rb.angularVelocity = new Vector3(velocity.z, 0f, -velocity.x) * 1.5f;
            }
            if (GameManager.Instance) GameManager.Instance.OnParcelReleased(this, rb.linearVelocity);
        }

        /// <summary>Final state reached (counted once); the parcel returns to the pool after the delay.</summary>
        public void Resolve(ParcelState final, float despawnDelay)
        {
            state = final;
            counted = true;
            stateTimer = despawnDelay;
            SetPulse(false);
        }

        void Update()
        {
            switch (state)
            {
                case ParcelState.Sorted:
                case ParcelState.WrongBin:
                case ParcelState.Missed:
                case ParcelState.Dropped:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f && pool) pool.Return(this);
                    break;
                case ParcelState.Flying:
                    if (onFloor && !practice && rb.linearVelocity.sqrMagnitude < 0.09f)
                    {
                        restTimer += Time.deltaTime;
                        if (restTimer >= 1.5f && GameManager.Instance) { GameManager.Instance.ReportDropped(this); break; }
                    }
                    else restTimer = 0f;
                    if (transform.position.y < -2f || transform.position.sqrMagnitude > 2500f)
                    {
                        if (GameManager.Instance) GameManager.Instance.ReportDropped(this); else Resolve(ParcelState.Dropped, 0.1f);
                    }
                    break;
                case ParcelState.OnBelt:
                    bool about = belt != null && belt.running && !silent && belt.TimeToEnd(this) < 1.5f;
                    if (about)
                    {
                        float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 12f);
                        SetEmission(new Color(0.9f, 0.05f, 0.05f) * (0.35f + 0.65f * k));
                        pulseOn = true;
                    }
                    else if (pulseOn) SetPulse(false);
                    break;
            }
        }

        void SetEmission(Color c)
        {
            if (!body) return;
            body.GetPropertyBlock(mpb, 0);
            mpb.SetColor(EmissionId, c);
            body.SetPropertyBlock(mpb, 0);
        }

        void SetPulse(bool on)
        {
            pulseOn = on;
            if (!body) return;
            if (!on) body.SetPropertyBlock(null, 0);
        }

        void OnCollisionEnter(Collision c)
        {
            if (c.collider.GetComponent<FloorDropDetector>() != null) onFloor = true;
            if (state != ParcelState.Flying) return;
            var surf = c.collider.GetComponent<BeltSurfaceScroller>();
            if (surf != null && surf.belt != null && surf.belt.isActiveAndEnabled && surf.belt.acceptRejoin)
                surf.belt.Rejoin(this);
        }

        void OnCollisionStay(Collision c)
        {
            if (c.collider.GetComponent<FloorDropDetector>() != null) onFloor = true;
        }

        void OnCollisionExit(Collision c)
        {
            if (c.collider.GetComponent<FloorDropDetector>() != null) onFloor = false;
        }
    }
}