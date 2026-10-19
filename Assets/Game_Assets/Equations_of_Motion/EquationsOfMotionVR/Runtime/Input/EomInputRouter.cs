using System;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Single command path for XR and desktop. Bridges write pointer states; the router resolves hover, button presses and
    /// block grabs (XR direct grip, XR ray-trigger pull, desktop drag) and forwards commands. Pause blocks scored actions.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class EomInputRouter : MonoBehaviour
    {
        public const int Slots = 3;
        public EomBlockSnapController snap;
        public EomDesktopBlockDrag desktopDrag;
        public EomComfortSettings comfort;
        public EomGameConfig config;
        public Transform blockFacing;
        public LineRenderer[] rayLines = new LineRenderer[2];
        public float rayLength = 8f;
        public float heldForwardOffset = 0.07f;

        public bool XrMode;
        public bool BlocksEnabled;
        public int blasterSlot = -1;
        public bool Paused { get; private set; }
        public event Action<EomCommand, int> CommandRaised;
        public event Action<bool> PauseChanged;

        readonly EomPointerState[] pointers = new EomPointerState[Slots];
        readonly EomPressButton[] hover = new EomPressButton[Slots];
        readonly EomSymbolBlock[] held = new EomSymbolBlock[Slots];
        readonly bool[] heldByTrigger = new bool[Slots];
        readonly int[] grabFrame = new int[Slots];
        readonly bool[] consumed = new bool[Slots];
        readonly RaycastHit[] hits = new RaycastHit[32];

        public void SetPointer(int slot, EomPointerState p) { if (slot < 0 || slot >= Slots) return; p.Slot = slot; pointers[slot] = p; }
        public EomPointerState Get(int slot) { return pointers[slot]; }
        public bool ConsumedThisFrame(int slot) { return slot >= 0 && slot < Slots && consumed[slot]; }
        public EomSymbolBlock Held(int slot) { return held[slot]; }
        public EomPressButton Hover(int slot) { return hover[slot]; }

        public void Raise(EomCommand c, int arg = 0)
        {
            if (c == EomCommand.PauseToggle) { SetPaused(!Paused); return; }
            if (CommandRaised != null) CommandRaised(c, arg);
        }

        public void SetPaused(bool p)
        {
            if (Paused == p) return;
            Paused = p;
            if (p) CancelHolds();
            if (PauseChanged != null) PauseChanged(p);
        }

        public void CancelHolds()
        {
            for (int s = 0; s < Slots; s++) if (held[s] != null) { if (snap != null) snap.Cancel(held[s]); held[s] = null; }
            if (desktopDrag != null) desktopDrag.Cancel();
        }

        /// <summary>Nearest collider along the ray; returns the button or block it belongs to (anything else blocks).</summary>
        public void Resolve(Ray ray, float range, out EomPressButton button, out EomSymbolBlock block, out float distance)
        {
            button = null; block = null; distance = float.MaxValue;
            int n = Physics.RaycastNonAlloc(ray, hits, range, ~0, QueryTriggerInteraction.Collide);
            Collider best = null;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (hits[i].distance >= distance) continue;
                if (held[0] != null && c.transform.IsChildOf(held[0].transform)) continue;
                if (held[1] != null && c.transform.IsChildOf(held[1].transform)) continue;
                if (desktopDrag != null && desktopDrag.Held != null && c.transform.IsChildOf(desktopDrag.Held.transform)) continue;
                if (c.isTrigger && c.GetComponentInParent<EomPressButton>() == null) continue;
                distance = hits[i].distance; best = c;
            }
            if (best == null) return;
            button = best.GetComponentInParent<EomPressButton>();
            if (button == null) block = best.GetComponentInParent<EomSymbolBlock>();
        }

        void SetHover(int slot, EomPressButton b)
        {
            if (hover[slot] == b) return;
            if (hover[slot] != null)
            {
                bool still = false;
                for (int k = 0; k < Slots; k++) if (k != slot && hover[k] == hover[slot]) still = true;
                if (!still) hover[slot].SetHover(false);
            }
            hover[slot] = b;
            if (b != null) b.SetHover(true);
        }

        bool Grab(int slot, EomSymbolBlock b, bool byTrigger)
        {
            if (b == null || snap == null || !BlocksEnabled || Paused) return false;
            if (!snap.Grab(b, slot)) return false;
            held[slot] = b; heldByTrigger[slot] = byTrigger; grabFrame[slot] = Time.frameCount;
            return true;
        }

        void Update()
        {
            for (int s = 0; s < Slots; s++)
            {
                consumed[s] = false;
                var p = pointers[s];
                if (!p.Active)
                {
                    SetHover(s, null);
                    if (held[s] != null) { if (snap != null) snap.Cancel(held[s]); held[s] = null; }
                    Line(s, false, p, 0f);
                    continue;
                }
                if (held[s] != null && held[s].HeldBy != s) held[s] = null; // cancelled elsewhere
                if (held[s] != null)
                {
                    SetHover(s, null);
                    var rot = blockFacing != null ? blockFacing.rotation : Quaternion.LookRotation(p.Direction);
                    snap.Move(held[s], p.GripPosition + p.Direction.normalized * heldForwardOffset, rot);
                    bool toggle = comfort != null && comfort.toggleGrab;
                    bool release = heldByTrigger[s] ? (toggle ? p.TriggerDown : p.TriggerUp) : (toggle ? p.GripDown : p.GripUp);
                    if (release && Time.frameCount != grabFrame[s]) { snap.Release(held[s]); held[s] = null; }
                    consumed[s] = true;
                    Line(s, false, p, 0f);
                    continue;
                }

                EomPressButton btn; EomSymbolBlock blk; float dist;
                Resolve(p.Ray, s == 2 ? 60f : rayLength, out btn, out blk, out dist);
                SetHover(s, btn);
                Line(s, s != blasterSlot, p, dist < float.MaxValue ? dist : rayLength);

                if (s == 2 && desktopDrag != null && (desktopDrag.Held != null || (BlocksEnabled && !Paused && blk != null && p.TriggerDown)))
                {
                    if (desktopDrag.Process(p, blk)) { consumed[s] = true; continue; }
                }
                if (p.TriggerDown)
                {
                    if (btn != null) { btn.TryPress(s, Paused); consumed[s] = true; }
                    else if (s < 2 && blk != null && Grab(s, blk, true)) consumed[s] = true;
                }
                if (s < 2 && p.GripDown && !consumed[s])
                {
                    float r = config != null ? config.grabRadius : 0.13f;
                    var near = snap != null ? snap.NearestGrabbable(p.GripPosition, r) : null;
                    if (near == null && blk != null && dist < 1.5f) near = blk;
                    if (Grab(s, near, false)) consumed[s] = true;
                }
            }
        }

        void Line(int slot, bool on, EomPointerState p, float length)
        {
            if (slot > 1 || rayLines == null || slot >= rayLines.Length || rayLines[slot] == null) return;
            var l = rayLines[slot];
            if (!on || !p.Active || p.IsMouse) { if (l.enabled) l.enabled = false; return; }
            l.enabled = true;
            l.positionCount = 2;
            l.SetPosition(0, p.Origin);
            l.SetPosition(1, p.Origin + p.Direction.normalized * Mathf.Min(length, rayLength));
        }
    }
}