using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Turns router pointer states into hover, press and grab on <see cref="ArIControlInteractable"/> objects.
    /// XR: ray + trigger presses buttons; grip grabs the nearest lever or stick within reach (direct grab).
    /// Mouse: click presses buttons; press-and-drag on a handle grabs it, using the lever's swing plane.
    /// </summary>
    [DefaultExecutionOrder(-70)]
    public sealed class ArControllerRayInteractor : MonoBehaviour
    {
        public ArControlInputRouter router;
        public ArLeverInteractable[] levers = new ArLeverInteractable[0];
        public ArAlignmentStickInteractable stick;
        public LineRenderer[] xrRayLines = new LineRenderer[2];
        public float maxDistance = 14f;
        public float xrRayLength = 3.5f;
        /// <summary>Console controls (buttons, levers, dial, stick) only respond when the learner is inside the reach zone.</summary>
        public ArPlayerLocomotion locomotion;
        public Transform consoleRoot;

        readonly ArIControlInteractable[] hover = new ArIControlInteractable[ArControlInputRouter.PointerSlots];
        readonly ArIControlInteractable[] grabbed = new ArIControlInteractable[ArControlInputRouter.PointerSlots];
        readonly RaycastHit[] hits = new RaycastHit[24];

        public ArIControlInteractable Hover(int slot) { return hover[slot]; }
        public ArIControlInteractable Grabbed(int slot) { return grabbed[slot]; }
        /// <summary>Total pointer presses delivered to buttons (diagnostics).</summary>
        public int ButtonPresses { get; private set; }

        static ArIControlInteractable Resolve(Collider c)
        {
            var b = c.GetComponentInParent<ArPushButtonInteractable>();
            if (b != null) return b;
            var t = c.GetComponentInParent<ArTeleportPoint>();
            if (t != null) return t;
            var l = c.GetComponentInParent<ArLeverInteractable>();
            if (l != null) return l;
            return c.GetComponentInParent<ArAlignmentStickInteractable>();
        }

        /// <summary>False for console controls while the learner stands outside the reach zone.</summary>
        bool ReachOk(ArIControlInteractable it)
        {
            if (locomotion == null || locomotion.InReach || consoleRoot == null || it == null || it.Anchor == null) return true;
            return !it.Anchor.IsChildOf(consoleRoot);
        }

        ArIControlInteractable RayTarget(Ray ray, out float distance)
        {
            int n = Physics.RaycastNonAlloc(ray, hits, maxDistance, ~0, QueryTriggerInteraction.Collide);
            ArIControlInteractable best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= bestD) continue;
                var it = Resolve(hits[i].collider);
                if (it != null && it.Interactable && ReachOk(it)) { best = it; bestD = hits[i].distance; }
            }
            distance = bestD;
            return best;
        }

        ArIControlInteractable NearestGrabbable(Vector3 point)
        {
            ArIControlInteractable best = null;
            float bestD = float.MaxValue;
            foreach (var l in levers)
            {
                if (l == null || !l.Interactable || l.IsGrabbed || !ReachOk(l)) continue;
                float d = l.DistanceToHandle(point);
                if (d < l.grabRadius && d < bestD) { best = l; bestD = d; }
            }
            if (stick != null && stick.Interactable && !stick.IsGrabbed && ReachOk(stick))
            {
                float d = stick.DistanceToHandle(point);
                if (d < stick.grabRadius && d < bestD) { best = stick; bestD = d; }
            }
            return best;
        }

        /// <summary>Hand position used for grabbing: the controller for XR, the swing-plane intersection of the mouse ray otherwise.</summary>
        Vector3 HandPoint(ArPointerState p, ArIControlInteractable target)
        {
            if (!p.IsMouse) return p.Origin;
            Transform anchor = target.Anchor;
            Transform pivot = anchor;
            var lever = target as ArLeverInteractable;
            var st = target as ArAlignmentStickInteractable;
            Vector3 normal;
            if (lever != null) { pivot = lever.pivot; normal = (pivot.parent != null ? pivot.parent : pivot).right; }
            else if (st != null) { pivot = st.pivot; normal = (pivot.parent != null ? pivot.parent : pivot).forward; }
            else normal = -p.Direction;
            var plane = new Plane(normal, pivot.position);
            float enter;
            if (plane.Raycast(p.Ray, out enter)) return p.Ray.GetPoint(enter);
            return anchor.position;
        }

        void Update()
        {
            if (router == null) return;
            // While "WHO IS PLAYING?" is open it draws its own controller rays: this pointer stays hidden and presses nothing.
            if (TeachingAndLearning.StudentData.StudentPrompt.IsOpen)
            {
                for (int slot = 0; slot < ArControlInputRouter.PointerSlots; slot++)
                {
                    SetHover(slot, null);
                    if (grabbed[slot] != null) EndGrab(slot);
                    if (xrRayLines != null && slot < xrRayLines.Length && xrRayLines[slot] != null) xrRayLines[slot].enabled = false;
                }
                return;
            }
            for (int slot = 0; slot < ArControlInputRouter.PointerSlots; slot++)
            {
                var p = router.GetPointer(slot);
                UpdateLine(slot, p);
                if (!p.Active)
                {
                    SetHover(slot, null);
                    if (grabbed[slot] != null) EndGrab(slot);
                    continue;
                }

                // an active grab keeps going until released
                if (grabbed[slot] != null)
                {
                    bool release = p.GripReleasedThisFrame || !p.GripPressed;
                    if (release) EndGrab(slot);
                    else { grabbed[slot].OnGrabUpdate(HandPoint(p, grabbed[slot])); continue; }
                }

                float dist;
                var target = RayTarget(p.Ray, out dist);
                SetHover(slot, target);

                if (p.IsMouse)
                {
                    if (p.PressedThisFrame && target != null)
                    {
                        if (target is ArPushButtonInteractable || target is ArTeleportPoint) { ButtonPresses++; target.OnPressed(); }
                        else BeginGrab(slot, target, HandPoint(p, target));
                    }
                }
                else
                {
                    if (p.GripPressedThisFrame)
                    {
                        var g = NearestGrabbable(p.Origin);
                        if (g != null) BeginGrab(slot, g, p.Origin);
                    }
                    if (p.PressedThisFrame && (target is ArPushButtonInteractable || target is ArTeleportPoint)) { ButtonPresses++; target.OnPressed(); }
                }
            }
        }

        void BeginGrab(int slot, ArIControlInteractable target, Vector3 point)
        {
            grabbed[slot] = target;
            target.OnGrabBegin(point, slot > 1 ? 1 : slot);
        }

        void EndGrab(int slot)
        {
            if (grabbed[slot] != null) grabbed[slot].OnGrabEnd();
            grabbed[slot] = null;
        }

        void SetHover(int slot, ArIControlInteractable target)
        {
            if (hover[slot] == target) return;
            if (hover[slot] != null) hover[slot].OnHoverEnd();
            hover[slot] = target;
            if (target != null) target.OnHoverBegin();
        }

        void UpdateLine(int slot, ArPointerState p)
        {
            if (slot > 1 || xrRayLines == null || slot >= xrRayLines.Length || xrRayLines[slot] == null) return;
            var line = xrRayLines[slot];
            if (!p.Active) { if (line.enabled) line.enabled = false; return; }
            float dist;
            RayTarget(p.Ray, out dist);
            float len = dist < float.MaxValue ? Mathf.Min(dist, maxDistance) : xrRayLength;
            line.enabled = true;
            line.positionCount = 2;
            line.SetPosition(0, p.Origin);
            line.SetPosition(1, p.Origin + p.Direction * len);
        }
    }
}
