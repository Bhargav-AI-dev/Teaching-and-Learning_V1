using System;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Carries the level ball between its rack cup, a hand and the launcher socket. The hand only places the
    /// ball; it never throws it (no release velocity reaches the flight).</summary>
    public sealed class UniformBallHandler : MonoBehaviour
    {
        [SerializeField] internal UniformBallPool pool;
        [SerializeField] internal UniformLauncherSocket socket;
        [SerializeField] internal Transform desktopHoldAnchor;
        [SerializeField] internal UniformPressRelay[] ballRelays = new UniformPressRelay[3];
        [SerializeField] internal UniformPressRelay launcherRelay;
        [SerializeField] internal float grabRadius = 0.32f;

        UniformGuidedBall current;
        Transform holdingHand;
        bool handlingEnabled;

        public event Action Changed;

        public UniformGuidedBall Current => current;
        public bool IsSocketed => current != null && current.State == UniformBallState.Socketed;
        public bool IsHeld => current != null && current.State == UniformBallState.Held;
        public bool HandlingEnabled => handlingEnabled;

        void OnEnable()
        {
            for (int i = 0; i < ballRelays.Length; i++) if (ballRelays[i] != null) ballRelays[i].Pressed += OnBallPressed;
            if (launcherRelay != null) launcherRelay.Pressed += OnLauncherPressed;
        }

        void OnDisable()
        {
            for (int i = 0; i < ballRelays.Length; i++) if (ballRelays[i] != null) ballRelays[i].Pressed -= OnBallPressed;
            if (launcherRelay != null) launcherRelay.Pressed -= OnLauncherPressed;
        }

        Transform pointerHand;
        public void SetPointerHand(Transform hand) { pointerHand = hand; }

        void OnBallPressed() { if (handlingEnabled && current != null && current.State != UniformBallState.Held) Hold(pointerHand != null ? pointerHand : desktopHoldAnchor); }
        void OnLauncherPressed() { if (handlingEnabled && IsHeld) PutInSocket(); }

        public void SetLevel(UniformMotionLevelId level)
        {
            if (socket != null && socket.Launcher.HasBall) socket.Launcher.Release();
            pool.ShowOnly(level);
            current = pool.Get(level);
            holdingHand = null;
            Changed?.Invoke();
        }

        public void SetHandlingEnabled(bool value)
        {
            handlingEnabled = value;
            for (int i = 0; i < ballRelays.Length; i++) if (ballRelays[i] != null) ballRelays[i].Interactable = value;
            if (launcherRelay != null) launcherRelay.Interactable = value;
            if (!value && IsHeld) ReturnToRack();
        }

        /// <summary>Desktop E (and XR primary while holding): rack/socket -> hand -> socket.</summary>
        public void ToggleDesktop()
        {
            if (!handlingEnabled || current == null) return;
            if (current.State == UniformBallState.Held) PutInSocket();
            else if (current.State == UniformBallState.Racked) Hold(desktopHoldAnchor);
        }

        /// <summary>XR grip: picks the ball up when the hand is close enough to it.</summary>
        public void GripPressed(Transform hand)
        {
            if (!handlingEnabled || current == null || hand == null || IsHeld) return;
            if (Vector3.Distance(hand.position, current.Position) > grabRadius) return;
            Hold(hand);
        }

        /// <summary>XR grip release: inside the socket zone the ball is socketed, anywhere else it returns to its cup.</summary>
        public void GripReleased(Transform hand)
        {
            if (!IsHeld || hand != holdingHand) return;
            if (socket.TrySocket(current, current.Position)) { holdingHand = null; Changed?.Invoke(); }
            else ReturnToRack();
        }

        public void Hold(Transform hand)
        {
            if (current == null || hand == null) return;
            if (socket.Launcher.Socketed == current) socket.Launcher.Release();
            current.AttachTo(hand, UniformBallState.Held);
            holdingHand = hand;
            Changed?.Invoke();
        }

        public void PutInSocket()
        {
            if (current == null) return;
            socket.SocketDirect(current);
            holdingHand = null;
            Changed?.Invoke();
        }

        public void ReturnToRack()
        {
            if (current == null) return;
            if (socket.Launcher.Socketed == current) socket.Launcher.Release();
            pool.ReturnToRack(current);
            holdingHand = null;
            Changed?.Invoke();
        }

        void Update()
        {
            if (socket != null) socket.SetHighlight(handlingEnabled && IsHeld);
        }
    }
}