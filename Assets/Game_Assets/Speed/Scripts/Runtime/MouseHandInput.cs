// MouseHandInput: the desktop "mouse hand" (section 9.5). The right glove follows the mouse ray on a hand plane
// (belt top + 0.25 m, wheel +-0.30 m) inside the reach volume; left-click on a button presses it, left-click-hold grabs
// the nearest grabbable parcel within 0.25 m, release drops/throws with the glove velocity averaged over 0.10 s x 1.3
// (clamped to 6 m/s). A virtual mode lets the AutoPlayer bot and tests drive the same code path.
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpeedParcelSort
{
    public class MouseHandInput : MonoBehaviour, IHandInput
    {
        public Camera cam;
        public Transform rightGlove, leftGlove;
        public GloveHandPose rightPose, leftPose;
        public ParcelPool pool;
        public float planeY = 1.15f;
        public Vector2 reachX = new Vector2(-1.5f, 1.5f);
        public Vector2 reachZ = new Vector2(0.2f, 3.2f);
        public float wheelRange = 0.30f;
        public float smoothTime = 0.05f;
        public float grabRadius = 0.6f;
        public float clickGrabRange = 4.5f;
        public Vector3 leftRestLocal = new Vector3(-0.30f, -0.34f, 0.55f);
        public Vector3 holdOffset = new Vector3(0f, -0.10f, 0.02f);

        [Header("Virtual control (AutoPlayer / tests)")]
        public bool useVirtual;
        public Vector3 virtualTarget = new Vector3(0.3f, 1.15f, 0.8f);

        public PressableButton Hovered { get; private set; }
        public Parcel Held { get { return held; } }
        public Vector3 GlovePosition { get { return rightGlove ? rightGlove.position : Vector3.zero; } }
        public float Lift { get { return lift; } }
        public bool Active { get { return isActiveAndEnabled; } }

        Parcel held;
        Vector3 target, smoothVel;
        float lift;
        readonly Vector3[] hist = new Vector3[32];
        readonly float[] histT = new float[32];
        int histN;

        void OnEnable()
        {
            target = virtualTarget;
            if (rightGlove) rightGlove.position = target;
        }

        public Vector3 HandPosition(int hand) { return hand == 0 ? (leftGlove ? leftGlove.position : Vector3.zero) : GlovePosition; }
        public Parcel HeldParcel(int hand) { return hand == 1 ? held : null; }

        public void Haptic(int hand, float amplitude, float duration)
        {
            var p = hand == 0 ? leftPose : rightPose;
            if (p) p.Shake(amplitude, duration);
        }

        /// <summary>Reach box in the player's own frame (follows you as you walk): x across, z ahead of the eye.</summary>
        Vector3 ClampReach(Vector3 p)
        {
            if (cam == null) return p;
            Vector3 o = cam.transform.position; o.y = 0f;
            Quaternion q = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);
            Vector3 l = Quaternion.Inverse(q) * (p - o);
            l.x = Mathf.Clamp(l.x, reachX.x, reachX.y);
            l.z = Mathf.Clamp(l.z, reachZ.x + 0.15f, reachZ.y + 0.15f);
            l.y = Mathf.Clamp(l.y, planeY - wheelRange - 0.2f, planeY + wheelRange + 0.4f);
            return o + q * l;
        }

        void Update()
        {
            if (cam == null) return;
            if (!useVirtual) ReadMouse();
            else target = ClampReach(virtualTarget);

            if (rightGlove)
            {
                rightGlove.position = Vector3.SmoothDamp(rightGlove.position, target, ref smoothVel, smoothTime);
                Vector3 look = rightGlove.position - cam.transform.position;
                if (look.sqrMagnitude > 1e-4f) rightGlove.rotation = Quaternion.LookRotation(look.normalized, Vector3.up) * Quaternion.Euler(25f, 0f, 0f);
            }
            if (leftGlove) leftGlove.SetPositionAndRotation(cam.transform.TransformPoint(leftRestLocal), cam.transform.rotation * Quaternion.Euler(20f, 15f, 0f));

            int slot = histN % hist.Length;
            hist[slot] = GlovePosition; histT[slot] = Time.time; histN++;

            if (rightPose) rightPose.SetPose(held ? GlovePose.Grip : (Hovered ? GlovePose.Point : GlovePose.Open));
            if (leftPose) leftPose.SetPose(GlovePose.Open);
        }

        void ReadMouse()
        {
            var m = Mouse.current;
            if (m == null) return;
            Vector2 sp = m.position.ReadValue();
            Ray ray = cam.ScreenPointToRay(sp);

            Hovered = null;
            if (!m.rightButton.isPressed && Physics.Raycast(ray, out RaycastHit hit, 25f, ~0, QueryTriggerInteraction.Ignore))
                Hovered = hit.collider.GetComponentInParent<PressableButton>();
            PressableButton.DesktopHovered = Hovered;

            float wheel = m.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f) lift = Mathf.Clamp(lift + Mathf.Sign(wheel) * 0.04f, -wheelRange, wheelRange);

            float y = planeY + lift;
            if (Mathf.Abs(ray.direction.y) > 1e-4f)
            {
                float t = (y - ray.origin.y) / ray.direction.y;
                if (t > 0f) target = ClampReach(ray.origin + ray.direction * t);
                else target = ClampReach(ray.origin + ray.direction * 3f);
            }

            if (m.leftButton.wasPressedThisFrame)
            {
                if (Hovered != null) Hovered.Press(1);
                else if (!TryClickGrab(ray)) TryGrab();
            }
            if (m.leftButton.wasReleasedThisFrame && held != null) ReleaseHeld();
        }

        void FixedUpdate()
        {
            if (held == null) return;
            if (held.state != ParcelState.Held) { held = null; return; }
            held.rb.MovePosition(GlovePosition + holdOffset);
            held.rb.MoveRotation(Quaternion.Euler(0f, rightGlove ? rightGlove.eulerAngles.y : 0f, 0f));
        }

        public Parcel FindGrabbable(Vector3 at, float radius)
        {
            if (pool == null) return null;
            Parcel best = null;
            float bestD = radius * radius;
            var all = pool.All;
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if (!p.gameObject.activeInHierarchy || !p.CanGrab) continue;
                float d = (p.transform.position - at).sqrMagnitude;
                if (d <= bestD) { bestD = d; best = p; }
            }
            return best;
        }

        /// <summary>Clicking straight on a grabbable box (within reach range) grabs it; the hand jumps to it.</summary>
        public bool TryClickGrab(Ray ray)
        {
            if (held != null) return false;
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, clickGrabRange, ~0, QueryTriggerInteraction.Ignore)) return false;
            var p = hit.collider.attachedRigidbody ? hit.collider.attachedRigidbody.GetComponent<Parcel>() : null;
            if (p == null || !p.CanGrab) return false;
            SnapTo(p.transform.position - holdOffset);
            held = p;
            p.BeginHold(1, false);
            return true;
        }

        public bool TryGrab()
        {
            if (held != null) return false;
            var p = FindGrabbable(GlovePosition, grabRadius);
            if (p == null) return false;
            held = p;
            p.BeginHold(1, false);
            return true;
        }

        public Vector3 ReleaseVelocity()
        {
            int n = Mathf.Min(histN, hist.Length);
            if (n < 2) return Vector3.zero;
            int newest = (histN - 1) % hist.Length;
            float tNow = histT[newest];
            int oldest = newest;
            for (int k = 1; k < n; k++)
            {
                int idx = (newest - k + hist.Length) % hist.Length;
                oldest = idx;
                if (tNow - histT[idx] >= 0.10f) break;
            }
            float dt = tNow - histT[oldest];
            if (dt <= 1e-4f) return Vector3.zero;
            Vector3 v = (hist[newest] - hist[oldest]) / dt * 1.3f;
            return Vector3.ClampMagnitude(v, 6f);
        }

        public void ReleaseHeld()
        {
            if (held == null) return;
            var p = held;
            held = null;
            p.Release(ReleaseVelocity(), true);
        }

        // ---- virtual API ----
        public void SetVirtual(bool on) { useVirtual = on; }
        public void MoveTo(Vector3 world) { virtualTarget = world; }
        public void SnapTo(Vector3 world) { virtualTarget = world; target = ClampReach(world); if (rightGlove) rightGlove.position = target; smoothVel = Vector3.zero; }
        public bool AtTarget(float tolerance = 0.03f) { return (GlovePosition - ClampReach(virtualTarget)).sqrMagnitude <= tolerance * tolerance; }
        public void PressButton(PressableButton b) { if (b) b.Press(1); }
    }
}