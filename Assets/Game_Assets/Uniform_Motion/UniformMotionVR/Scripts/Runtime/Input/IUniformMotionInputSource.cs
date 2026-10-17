using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Package-independent semantic input shared by XR controllers, keyboard/mouse and tests.</summary>
    public interface IUniformMotionInputSource
    {
        bool IsAvailable { get; }
        bool IsXR { get; }
        void SetActiveMode(bool active);
        void Poll();

        /// <summary>Grip pressed (XR) or E (desktop): pick up / socket the ball.</summary>
        bool GrabPressed { get; }
        /// <summary>Grip released (XR only).</summary>
        bool GrabReleased { get; }
        /// <summary>The hand that pressed or released grab.</summary>
        Transform GrabHand { get; }
        /// <summary>Primary / ENTER: start, submit the prediction, launch, continue.</summary>
        bool ConfirmPressed { get; }
        /// <summary>Secondary / R: reset the current trial before it runs.</summary>
        bool ResetPressed { get; }
        bool PausePressed { get; }
        bool HintPressed { get; }
        /// <summary>1-based answer number pressed this frame, or 0.</summary>
        int OptionPressed { get; }
        /// <summary>-1 or +1 when the marker nudge was pressed this frame, else 0.</summary>
        int NudgePressed { get; }

        /// <summary>Travel input (left stick / WASD), x = strafe, y = forward.</summary>
        Vector2 MoveAxis { get; }
        /// <summary>Turn input (right stick x); the desktop turns with the mouse instead.</summary>
        float TurnAxis { get; }

        bool PointerAvailable { get; }
        Ray PointerRay { get; }
        bool PointerPressed { get; }
        Transform PointerHand { get; }
        void ReportPointerHit(bool hit, float distance, bool interactable);
        void Pulse(UniformHapticKind kind, float amplitude, float duration);
    }
}