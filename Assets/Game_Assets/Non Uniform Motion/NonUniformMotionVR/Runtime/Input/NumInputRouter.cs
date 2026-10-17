using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Polls the active input source (XR when a headset is active, otherwise desktop), raycasts its pointer against
    /// world buttons and forwards commands. Desktop and XR reach exactly the same gameplay methods through
    /// <see cref="Dispatch"/> and <see cref="NumWorldButton.Press"/>.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public sealed class NumInputRouter : MonoBehaviour
    {
        public NumInputSource desktop;
        public NumInputSource xr;
        public LayerMask pointerMask = 1 << 5;
        public float maxRayDistance = 80f;
        [Tooltip("Force desktop mode even when a headset is connected (testing).")]
        public bool forceDesktop;

        readonly List<NumInteractionCommand> buffer = new List<NumInteractionCommand>();
        readonly RaycastHit[] hits = new RaycastHit[16];
        NumPointerTarget hovered;
        NumInputSource active;

        public event Action<NumInteractionCommand> Command;
        public NumInputSource Active => active;
        public bool XRActive => active != null && active.IsXR;
        public NumPointerTarget Hovered => hovered;
        public int DispatchCount { get; private set; }
        public string LastSource { get; private set; } = "";

        void Start() { SelectSource(); }

        public void SelectSource()
        {
            var want = !forceDesktop && xr != null && xr.Available ? xr : desktop;
            if (want == active) return;
            if (active != null) active.SetActiveMode(false);
            else { if (desktop != null && desktop != want) desktop.SetActiveMode(false); if (xr != null && xr != want) xr.SetActiveMode(false); }
            active = want;
            if (active != null) active.SetActiveMode(true);
        }

        void Update()
        {
            if (Time.frameCount % 30 == 0) SelectSource();
            if (active == null) return;
            buffer.Clear();
            active.Poll(buffer);
            UpdatePointer();
            foreach (var c in buffer) Dispatch(c, active.IsXR ? "xr" : "desktop");
        }

        void UpdatePointer()
        {
            NumPointerTarget target = null;
            float dist = maxRayDistance;
            bool hit = false;
            if (active.PointerAvailable)
            {
                var ray = active.PointerRay;
                int n = Physics.RaycastNonAlloc(ray, hits, maxRayDistance, pointerMask, QueryTriggerInteraction.Collide);
                float best = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    var t = hits[i].collider.GetComponentInParent<NumPointerTarget>();
                    if (t == null || !t.IsInteractable) continue;
                    if (hits[i].distance < best) { best = hits[i].distance; target = t; }
                }
                if (target != null) { dist = best; hit = true; }
                active.ShowPointer(hit, ray.GetPoint(dist), target != null);
            }
            if (hovered != target)
            {
                if (hovered != null) hovered.SetHovered(false);
                hovered = target;
                if (hovered != null) hovered.SetHovered(true);
            }
            if (active.PointerPressed && hovered != null)
            {
                hovered.Press();
                active.Pulse(false, 0.3f, 0.05f);
            }
        }

        /// <summary>Single entry point for commands from any source (and tests).</summary>
        public void Dispatch(NumInteractionCommand command, string source = "code")
        {
            DispatchCount++;
            LastSource = source;
            Command?.Invoke(command);
        }

        public void PulseBoth(float amplitude, float duration)
        {
            if (active == null) return;
            active.Pulse(true, amplitude, duration);
            active.Pulse(false, amplitude, duration);
        }
    }
}