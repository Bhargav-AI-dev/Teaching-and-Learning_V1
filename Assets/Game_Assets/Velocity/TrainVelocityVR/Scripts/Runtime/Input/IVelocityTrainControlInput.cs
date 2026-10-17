using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Package-independent control contract with only four gameplay controls: speed (up/down), choose train
    /// (left/right), GO/OK and REVERSE, plus a pointer for answer buttons and pause. The XR implementation lives
    /// in a separate package-guarded assembly; the desktop one is always available.
    /// </summary>
    public interface IVelocityTrainControlInput
    {
        bool IsAvailable { get; }
        bool IsXR { get; }

        /// <summary>Read devices once per frame before any property is used.</summary>
        void Poll();

        /// <summary>Raw speed input in [-1, 1] (thumbstick Y or Up/Down). The router applies the dead zone.</summary>
        float ThrottleAxis { get; }
        /// <summary>Stick LEFT / Left arrow.</summary>
        bool SelectAPressed { get; }
        /// <summary>Stick RIGHT / Right arrow.</summary>
        bool SelectBPressed { get; }
        /// <summary>B button / R.</summary>
        bool ReversePressed { get; }
        /// <summary>A button / Enter: GO / OK.</summary>
        bool ConfirmPressed { get; }
        /// <summary>Desktop Space only (Level 3); in VR the red console button is pointed at.</summary>
        bool EmergencyBrakePressed { get; }
        bool PausePressed { get; }
        /// <summary>Walking: VR left stick / WASD (x = strafe, y = forward).</summary>
        Vector2 MoveAxis { get; }
        bool RunHeld { get; }

        bool PointerAvailable { get; }
        Ray PointerRay { get; }
        bool PointerPressed { get; }

        void ReportPointerHit(bool hit, float distance, bool interactable);
        void Pulse(VelocityHapticKind kind, float amplitude);
        void SetActiveMode(bool active);
    }
}