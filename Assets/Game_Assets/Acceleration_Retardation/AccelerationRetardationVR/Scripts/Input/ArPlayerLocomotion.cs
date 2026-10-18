using System;
using System.Collections;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Moves the learner around the launch yard deck: smooth thumbstick / WASD walking (relative to where the head faces), room-scale
    /// walking (the head position is simply clamped) and teleport points. An invisible rectangle (station space) keeps the learner on
    /// the deck, away from the console body and the blast side. The console controls only work inside the reach zone.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class ArPlayerLocomotion : MonoBehaviour
    {
        public Transform origin;
        public Transform cameraTransform;
        /// <summary>The frame the bounds are expressed in (PlayerStation). Its yaw follows the station when the lesson moves to the landing field.</summary>
        public Transform station;
        public ArControlInputRouter router;
        public ArScreenFader fader;
        public ArAccessibilitySettings settings;
        public ArTeleportPoint[] teleportPoints = new ArTeleportPoint[0];

        [Header("Invisible boundary (station space, metres)")]
        public float minX = -5.4f;
        public float maxX = 5.4f;
        public float minZ = -4.0f;
        public float maxZ = 0.12f;

        [Header("Console reach zone (station space)")]
        public float reachHalfWidth = 1.9f;
        public float reachBackLimit = -0.85f;

        public float deadZone = 0.15f;
        public float blinkSeconds = 0.12f;

        bool inReach = true;
        bool blinking;

        public event Action<bool> ReachChanged;

        public ArAccessibilitySettings Settings { get { return settings; } }
        public bool InReach { get { return inReach; } }
        public bool IsBlinking { get { return blinking; } }
        public int TeleportCount { get; private set; }

        /// <summary>The head position in station space.</summary>
        public Vector3 HeadLocal
        {
            get
            {
                if (station == null || cameraTransform == null) return Vector3.zero;
                return station.InverseTransformPoint(cameraTransform.position);
            }
        }

        public static Vector3 ClampToRect(Vector3 local, float minX, float maxX, float minZ, float maxZ)
        {
            local.x = Mathf.Clamp(local.x, minX, maxX);
            local.z = Mathf.Clamp(local.z, minZ, maxZ);
            return local;
        }

        public static bool IsInReach(Vector3 headLocal, float halfWidth, float backLimit)
        {
            return Mathf.Abs(headLocal.x) <= halfWidth && headLocal.z >= backLimit;
        }

        void Update()
        {
            if (origin == null || cameraTransform == null || station == null) return;
            if (blinking) return;
            ApplySmoothWalking(Time.unscaledDeltaTime);
            EnforceBounds();
            UpdateReach();
            bool tp = settings == null || settings.TeleportAllowed;
            foreach (var p in teleportPoints) if (p != null) p.SetShown(tp);
        }

        void ApplySmoothWalking(float dt)
        {
            if (router == null) return;
            if (settings != null && !settings.SmoothWalkingAllowed) return;
            Vector2 m = router.Move;
            if (m.magnitude < deadZone) return;
            if (m.magnitude > 1f) m.Normalize();
            float speed = settings != null ? settings.walkSpeed : 1.6f;
            Vector3 fwd = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.ProjectOnPlane(cameraTransform.up, Vector3.up);
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            origin.position += (fwd * m.y + right * m.x) * speed * dt;
        }

        /// <summary>Keeps the head inside the rectangle by shifting the rig (works for room-scale walking too).</summary>
        public void EnforceBounds()
        {
            Vector3 head = HeadLocal;
            Vector3 clamped = ClampToRect(head, minX, maxX, minZ, maxZ);
            if ((clamped - head).sqrMagnitude < 1e-8f) return;
            Vector3 shiftLocal = new Vector3(clamped.x - head.x, 0f, clamped.z - head.z);
            origin.position += station.TransformVector(shiftLocal);
        }

        void UpdateReach()
        {
            bool now = IsInReach(HeadLocal, reachHalfWidth, reachBackLimit);
            if (router != null) router.consoleInReach = now;
            if (now == inReach) return;
            inReach = now;
            if (ReachChanged != null) ReachChanged(now);
        }

        /// <summary>Moves the head above the world point (horizontally only), clamped to the deck. With the blink option the screen dips to black briefly.</summary>
        public void TeleportTo(Vector3 worldPoint, bool blink)
        {
            if (origin == null || cameraTransform == null) return;
            if (blink && fader != null && isActiveAndEnabled) { StartCoroutine(BlinkTeleport(worldPoint)); return; }
            ApplyTeleport(worldPoint);
        }

        void ApplyTeleport(Vector3 worldPoint)
        {
            Vector3 delta = worldPoint - cameraTransform.position;
            delta.y = 0f;
            origin.position += delta;
            EnforceBounds();
            UpdateReach();
            TeleportCount++;
        }

        IEnumerator BlinkTeleport(Vector3 worldPoint)
        {
            blinking = true;
            float t = 0f;
            while (t < blinkSeconds) { t += Time.unscaledDeltaTime; fader.SetAlpha(Mathf.Clamp01(t / blinkSeconds)); yield return null; }
            ApplyTeleport(worldPoint);
            t = 0f;
            while (t < blinkSeconds) { t += Time.unscaledDeltaTime; fader.SetAlpha(1f - Mathf.Clamp01(t / blinkSeconds)); yield return null; }
            fader.SetAlpha(0f);
            blinking = false;
        }

        /// <summary>Returns the rig to the design pose at the console (used when the station is moved to the landing field).</summary>
        public void ResetToConsole()
        {
            if (origin == null) return;
            origin.localPosition = Vector3.zero;
            UpdateReach();
        }
    }
}