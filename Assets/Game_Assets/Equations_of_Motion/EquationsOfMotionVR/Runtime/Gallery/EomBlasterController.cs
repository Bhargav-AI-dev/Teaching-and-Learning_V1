using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Educational pointer. Raycasts from the muzzle with a bounded range; the first non-blaster collider decides: a target
    /// selects its equation, anything else blocks (neutral). One selection per trigger press with a short cooldown.
    /// Optional aim assist accepts a near-miss within a small cone when the line of sight is clear.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class EomBlasterController : MonoBehaviour
    {
        public Transform visualRoot;
        public Transform muzzle;
        public EomInputRouter router;
        public EomGalleryController gallery;
        public EomShotFeedbackPool shots;
        public EomComfortSettings comfort;
        public EomGameConfig config;
        public EomProceduralAudio audioFx;
        public EomHapticFeedback haptics;
        public LineRenderer aimLine;
        public Transform leftHandMount;
        public Transform rightHandMount;
        public Transform desktopMount;
        public Transform standMount;

        readonly RaycastHit[] hits = new RaycastHit[24];
        float lastShot = -10f;
        public int Shots { get; private set; }
        public EomShotResult LastResult { get; private set; }
        public int ActiveSlot { get; private set; } = -1;

        float Range { get { return config != null ? config.galleryRange : 30f; } }

        bool Owned(Collider c) { return visualRoot != null && c.transform.IsChildOf(visualRoot); }

        /// <summary>First relevant hit along the ray (skips the blaster and trigger volumes).</summary>
        public bool FirstHit(Ray ray, out RaycastHit hit)
        {
            hit = default(RaycastHit);
            int n = Physics.RaycastNonAlloc(ray, hits, Range, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= best || Owned(hits[i].collider)) continue;
                best = hits[i].distance; hit = hits[i]; found = true;
            }
            return found;
        }

        EomEquationTarget AimAssist(Ray ray)
        {
            if (gallery == null || comfort == null || !comfort.aimAssist) return null;
            float maxDeg = config != null ? config.aimAssistDegrees : 6f;
            EomEquationTarget best = null;
            float bestDeg = maxDeg;
            foreach (var t in gallery.targets)
            {
                if (t == null) continue;
                var to = t.AimPoint - ray.origin;
                float deg = Vector3.Angle(ray.direction, to);
                if (deg > bestDeg || to.magnitude > Range) continue;
                RaycastHit h;
                if (FirstHit(new Ray(ray.origin, to.normalized), out h) && h.collider.GetComponentInParent<EomEquationTarget>() == t) { best = t; bestDeg = deg; }
            }
            return best;
        }

        /// <summary>Fires one shot along the ray. Shared by XR trigger, mouse click and tests.</summary>
        public EomShotResult Fire(Ray ray)
        {
            if (gallery == null || !gallery.CanAct) return LastResult = EomShotResult.Ignored;
            float cd = config != null ? config.shotCooldown : 0.25f;
            if (Time.time - lastShot < cd) return LastResult = EomShotResult.Ignored;
            lastShot = Time.time;
            Shots++;
            if (audioFx != null) audioFx.Play(EomSound.Laser);
            if (haptics != null && ActiveSlot >= 0) haptics.Pulse(ActiveSlot, 0.3f, 0.05f);
            RaycastHit hit;
            EomEquationTarget target = null;
            Vector3 end = ray.GetPoint(Range);
            bool any = FirstHit(ray, out hit);
            if (any) { end = hit.point; target = hit.collider.GetComponentInParent<EomEquationTarget>(); }
            if (target == null)
            {
                var assisted = AimAssist(ray);
                if (assisted != null) { target = assisted; end = assisted.AimPoint; }
            }
            if (shots != null) shots.Show(ray.origin, end, new Color(1f, 0.25f, 0.2f, 1f));
            if (target != null) { gallery.Select(target.Equation, target); return LastResult = EomShotResult.Target; }
            if (gallery.presenter != null) gallery.presenter.SetFeedback(any ? "Something is in the way \u2014 aim at a target." : "Missed \u2014 no selection made. Aim at a target and try again.", new Color(0.95f, 0.96f, 1f));
            return LastResult = any ? EomShotResult.Blocked : EomShotResult.NoHit;
        }

        void Mount(Transform m)
        {
            if (visualRoot == null || m == null || visualRoot.parent == m) return;
            visualRoot.SetParent(m, false);
            visualRoot.localPosition = Vector3.zero;
            visualRoot.localRotation = Quaternion.identity;
        }

        void Update()
        {
            bool live = gallery != null && gallery.Active;
            if (!live) { if (aimLine != null) aimLine.enabled = false; Mount(standMount); ActiveSlot = -1; return; }
            bool xr = router != null && router.XrMode;
            int slot = xr ? (comfort != null && comfort.leftHanded ? 0 : 1) : 2;
            ActiveSlot = slot;
            if (router != null) router.blasterSlot = slot;
            Mount(xr ? (slot == 0 ? leftHandMount : rightHandMount) : desktopMount);
            if (muzzle == null) return;
            Ray ray;
            if (!xr && router != null)
            {
                var mouse = router.Get(2);
                Vector3 aimAt = mouse.Ray.GetPoint(Range);
                RaycastHit mh;
                if (FirstHit(mouse.Ray, out mh)) aimAt = mh.point;
                if (visualRoot != null) visualRoot.rotation = Quaternion.LookRotation(aimAt - visualRoot.position, Vector3.up);
                ray = new Ray(muzzle.position, (aimAt - muzzle.position).normalized);
            }
            else ray = new Ray(muzzle.position, muzzle.forward);

            if (aimLine != null)
            {
                RaycastHit ah;
                Vector3 end = FirstHit(ray, out ah) ? ah.point : ray.GetPoint(Range);
                aimLine.enabled = true;
                aimLine.positionCount = 2;
                aimLine.SetPosition(0, ray.origin); aimLine.SetPosition(1, end);
            }
            if (router == null) return;
            var p = router.Get(slot);
            if (p.Active && p.TriggerDown && !router.ConsumedThisFrame(slot) && !router.Paused) Fire(ray);
        }
    }
}