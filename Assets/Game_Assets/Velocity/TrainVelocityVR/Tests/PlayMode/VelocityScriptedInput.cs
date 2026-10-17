using UnityEngine;

namespace TeachingAndLearning.VelocityVR.Tests
{
    /// <summary>Feeds autopilot commands through the same IVelocityTrainControlInput API the devices use.</summary>
    public sealed class VelocityScriptedInput : IVelocityTrainControlInput
    {
        VelocityCommand pending, current;
        public void Set(VelocityCommand command) { pending = command; }
        public bool IsAvailable => true;
        public bool IsXR => false;
        public void Poll() { current = pending; pending = new VelocityCommand { throttle = current.throttle }; }
        public float ThrottleAxis => current.throttle;
        public bool SelectAPressed => current.selectA;
        public bool SelectBPressed => current.selectB;
        public bool ReversePressed => current.reverse;
        public bool ConfirmPressed => current.confirm;
        public bool EmergencyBrakePressed => current.emergencyBrake;
        public bool PausePressed => current.pause;
        public Vector2 MoveAxis { get; set; }
        public bool RunHeld => false;
        public bool PointerAvailable => false;
        public Ray PointerRay => default;
        public bool PointerPressed => false;
        public void ReportPointerHit(bool hit, float distance, bool interactable) { }
        public void Pulse(VelocityHapticKind kind, float amplitude) { }
        public void SetActiveMode(bool active) { }
    }
}