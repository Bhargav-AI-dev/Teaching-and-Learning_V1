using TMPro;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    public enum NSGlassState
    {
        Idle,
        Highlighted,
        NextTarget,
        InReach,
        WrongFeedback,
        Broken
    }

    /// <summary>
    /// Floating numbered window (PF_NS_NumberGlass). Marker component for the strike sensor; stationary trigger collider, no rigidbody,
    /// not an XR interactable (cannot be grabbed or ray-selected). It hovers in the air with no stand: only the visual child bobs
    /// (about +/-6 cm at 0.4 Hz) and sways (under 3 degrees); the root, its collider and its face normal never move, so the punch
    /// gate (rig-relative fist speed along the root's +Z) is unaffected. The collider is tall enough to cover the bob range.
    /// Its +Z points outward, so the readable face looks at the standing station.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NSNumberGlass : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] int stationId;
        [Tooltip("Bobbing visual (pane, rim, labels). The collider stays on the root.")]
        public Transform visualRoot;
        public Renderer paneRenderer;
        public Renderer rimRenderer;
        public TMP_Text numberLabel;
        public TMP_Text statusLabel;
        public BoxCollider hitCollider;
        [Tooltip("Small checked marker left behind after a successful smash.")]
        public GameObject checkMarker;
        /// <summary>Hover bob amplitude (m); the prefab's collider is padded by this much above and below.</summary>
        public const float FloatBobAmplitude = 0.06f;
        public float bobAmplitude = FloatBobAmplitude;
        [Tooltip("Bob angular speed (rad/s): 2.5 = about 0.4 Hz, peak vertical speed about 0.15 m/s.")]
        public float bobSpeed = 2.5f;
        [Tooltip("Gentle yaw/tilt sway of the visual (degrees, keep under 3).")]
        public float swayDegrees = 2f;
        [Tooltip("Extra decorative renderers (frame gems, crest) that follow the rim colour.")]
        public Renderer[] accentRenderers;

        Color accent = NSPalette.Cyan;
        float crackUntil = -1f;
        Vector3 visualScale = Vector3.one;

        MaterialPropertyBlock block;
        NSGlassState baseState = NSGlassState.Idle;
        bool inReach;
        bool home;
        float wrongUntil = -1f;
        float bobPhase;
        Vector3 visualRest;
        Quaternion visualRestRot = Quaternion.identity;
        NSGlassState shown = (NSGlassState)(-1);
        bool shownHome;

        public int StationId { get { return stationId; } }
        public NSGlassState State { get; private set; }
        public bool IsBroken { get { return State == NSGlassState.Broken; } }
        public bool IsHome { get { return home; } }
        /// <summary>Outward normal: the direction a reach from the track moves into the glass.</summary>
        public Vector3 FaceNormal { get { return transform.forward; } }
        public Vector3 Centre { get { return hitCollider != null ? hitCollider.bounds.center : transform.position; } }
        /// <summary>Side accent colour of this window (used for idle rims and shard glints).</summary>
        public Color AccentColor { get { return accent; } }

        /// <summary>Each side of the square has its own accent colour (state colours still take priority).</summary>
        public void SetAccent(Color c)
        {
            accent = c;
            Apply(true);
        }

        /// <summary>Soft hit (not hard enough to break): a short white crack flash and wobble; the window stays intact.</summary>
        public void Crack()
        {
            if (IsBroken) return;
            crackUntil = Time.time + 0.3f;
        }

        /// <summary>The window's number: its position in metres along the track from START, with a small unit.</summary>
        public static string LabelText(int stationId) { return NSTrackGeometry.Label(stationId) + "<size=40%> m</size>"; }

        public void SetStationId(int id)
        {
            stationId = id;
            if (numberLabel != null) numberLabel.text = LabelText(id);
        }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            if (visualRoot != null) { visualRest = visualRoot.localPosition; visualRestRot = visualRoot.localRotation; visualScale = visualRoot.localScale; }
            bobPhase = stationId * 2.39996f;   // golden-angle offsets: neighbouring windows never bob in sync
            if (numberLabel != null) numberLabel.text = LabelText(stationId);
            State = NSGlassState.Idle;
            Apply(true);
        }

        /// <summary>Idle, Highlighted (all eligible targets) or NextTarget. Ignored while broken.</summary>
        public void SetBaseState(NSGlassState state)
        {
            if (state == NSGlassState.Broken || state == NSGlassState.WrongFeedback || state == NSGlassState.InReach) state = NSGlassState.Idle;
            baseState = state;
            Refresh();
        }

        public void SetInReach(bool value)
        {
            if (inReach == value) return;
            inReach = value;
            Refresh();
        }

        /// <summary>Station 0 shows as the protected home marker unless the home step is active.</summary>
        public void SetHome(bool value)
        {
            if (home == value) return;
            home = value;
            Refresh();
        }

        /// <summary>Amber feedback for an intentional wrong or out-of-order hit; the glass stays intact.</summary>
        public void FlashWrong(float seconds = 1.2f)
        {
            if (IsBroken) return;
            wrongUntil = Time.time + seconds;
            Refresh();
        }

        /// <summary>Accepted hit: intact visual, label and collider disappear immediately; a small check marker remains.</summary>
        public void Break()
        {
            State = NSGlassState.Broken;
            if (visualRoot != null) visualRoot.gameObject.SetActive(false);
            if (hitCollider != null) hitCollider.enabled = false;
            if (checkMarker != null) checkMarker.SetActive(true);
        }

        /// <summary>Fresh round: the window is rebuilt.</summary>
        public void Restore()
        {
            State = NSGlassState.Idle;
            baseState = NSGlassState.Idle;
            inReach = false;
            wrongUntil = -1f;
            crackUntil = -1f;
            if (visualRoot != null) { visualRoot.gameObject.SetActive(true); visualRoot.localScale = visualScale; visualRoot.localPosition = visualRest; visualRoot.localRotation = visualRestRot; }
            if (hitCollider != null) hitCollider.enabled = true;
            if (checkMarker != null) checkMarker.SetActive(false);
            Apply(true);
        }

        void Refresh()
        {
            if (IsBroken) return;
            if (Time.time < wrongUntil) State = NSGlassState.WrongFeedback;
            else if (inReach && baseState == NSGlassState.NextTarget) State = NSGlassState.InReach;
            else State = baseState;
            Apply(false);
        }

        void Update()
        {
            if (IsBroken) return;
            if (visualRoot != null) Hover(Time.time);
            if (wrongUntil > 0f && Time.time >= wrongUntil) { wrongUntil = -1f; Refresh(); }
            if (State == NSGlassState.NextTarget || State == NSGlassState.InReach) Pulse();
            if (crackUntil > 0f) CrackRipple();
        }

        /// <summary>Floating motion of the visual only (bob + slow yaw/tilt sway). Not called once broken (the visual is hidden).</summary>
        void Hover(float t)
        {
            float a = t * bobSpeed + bobPhase;
            visualRoot.localPosition = visualRest + Vector3.up * (Mathf.Sin(a) * bobAmplitude);
            float s = Mathf.Clamp(swayDegrees, 0f, 3f);
            visualRoot.localRotation = visualRestRot * Quaternion.Euler(Mathf.Sin(a * 0.61f + 1.3f) * s * 0.6f, Mathf.Sin(a * 0.43f) * s, Mathf.Sin(a * 0.77f + 0.4f) * s * 0.5f);
        }

        void CrackRipple()
        {
            float left = crackUntil - Time.time;
            if (left <= 0f)
            {
                crackUntil = -1f;
                if (visualRoot != null) visualRoot.localScale = visualScale;
                Apply(true);
                return;
            }
            float k = left / 0.3f;
            if (visualRoot != null) visualRoot.localScale = visualScale * (1f + 0.04f * Mathf.Sin(Time.time * 70f) * k);
            if (paneRenderer != null)
            {
                paneRenderer.GetPropertyBlock(block);
                block.SetColor(BaseColorId, new Color(1f, 1f, 1f, 0.35f + 0.4f * k));
                block.SetColor(EmissionColorId, Color.white * (1.5f * k));
                paneRenderer.SetPropertyBlock(block);
            }
        }

        void Pulse()
        {
            if (rimRenderer == null) return;
            float k = 0.65f + 0.35f * Mathf.Sin(Time.time * 4.2f);
            Color c = State == NSGlassState.InReach ? NSPalette.InReachWhite : NSPalette.NextGold;
            rimRenderer.GetPropertyBlock(block);
            block.SetColor(EmissionColorId, c * (1.2f + 1.6f * k));
            rimRenderer.SetPropertyBlock(block);
        }

        void Apply(bool force)
        {
            if (!force && shown == State && shownHome == home) return;
            shown = State;
            shownHome = home;
            if (block == null) block = new MaterialPropertyBlock();

            Color rim, pane;
            string status;
            float glow;
            switch (State)
            {
                case NSGlassState.Highlighted: rim = NSPalette.TargetGreen; pane = NSPalette.TargetGreen; status = "TARGET"; glow = 1.4f; break;
                case NSGlassState.NextTarget: rim = NSPalette.NextGold; pane = NSPalette.NextGold; status = "NEXT"; glow = 2.0f; break;
                case NSGlassState.InReach: rim = NSPalette.InReachWhite; pane = NSPalette.NextGold; status = "PUNCH!"; glow = 2.4f; break;
                case NSGlassState.WrongFeedback: rim = NSPalette.WrongAmber; pane = NSPalette.WrongAmber; status = "NOT NEXT"; glow = 2.0f; break;
                default:
                    if (home) { rim = NSPalette.HomeTeal; pane = NSPalette.HomeTeal; status = "HOME"; glow = 1.2f; }
                    else { rim = accent; pane = Color.Lerp(new Color(0.88f, 0.95f, 1f), accent, 0.15f); status = ""; glow = 0.6f; }   // calm frosted glass
                    break;
            }

            if (rimRenderer != null)
            {
                rimRenderer.GetPropertyBlock(block);
                block.SetColor(BaseColorId, rim);
                block.SetColor(EmissionColorId, rim * glow);
                rimRenderer.SetPropertyBlock(block);
            }
            if (accentRenderers != null)
                foreach (var ar in accentRenderers)
                {
                    if (ar == null) continue;
                    ar.GetPropertyBlock(block);
                    block.SetColor(BaseColorId, rim);
                    block.SetColor(EmissionColorId, rim * (glow + 0.6f));
                    ar.SetPropertyBlock(block);
                }
            if (paneRenderer != null)
            {
                paneRenderer.GetPropertyBlock(block);
                var p = pane;
                p.a = State == NSGlassState.Idle && !home ? 0.26f : 0.34f;
                block.SetColor(BaseColorId, p);
                block.SetColor(EmissionColorId, pane * 0.12f);
                paneRenderer.SetPropertyBlock(block);
            }
            if (statusLabel != null)
            {
                statusLabel.text = status;
                statusLabel.color = rim;
            }
            if (numberLabel != null) numberLabel.color = Color.white;
        }
    }
}
