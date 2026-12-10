using System;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// Single point where XR and desktop input meet. Both bridges feed the same abstract axes and actions, so a lever pull,
    /// a key press and a thumbstick push produce identical <see cref="ArRocketControlCommand"/> values and
    /// <see cref="ArControlAction"/> events.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public sealed class ArControlInputRouter : MonoBehaviour
    {
        public const int PointerSlots = 3;
        /// <summary>Lever speed for keyboard / thumbstick input, value units per second.</summary>
        public const float KeyboardLeverRate = 0.75f;
        /// <summary>Level 3 brake lever speed for keyboard / thumbstick input: twice the throttle's, so it answers the stick quickly.</summary>
        public const float BrakeLeverRate = 2f * KeyboardLeverRate;

        public ArLeverInteractable throttleLever;
        public ArLeverInteractable brakeLever;
        public ArAlignmentStickInteractable alignmentStick;
        public ArAccessibilitySettings settings;
        /// <summary>When false (popups, pause, evaluation) the levers still show but produce no command.</summary>
        public bool commandsEnabled = true;
        /// <summary>False when the learner has walked away from the console: the levers produce no command.</summary>
        public bool consoleInReach = true;

        readonly ArPointerState[] pointers = new ArPointerState[PointerSlots];
        ArMissionKind activeKind = ArMissionKind.Acceleration;
        float axisPrimary;
        float axisBrakeKey;
        float axisLateral;
        ArRocketControlCommand command;

        public event Action<ArControlAction> ActionTriggered;

        public ArRocketControlCommand Command { get { return command; } }
        public ArMissionKind ActiveKind { get { return activeKind; } }
        public ArControlAction LastAction { get; private set; }
        /// <summary>Walking input (x = right, y = forward), -1..1, from WASD or the left thumbstick.</summary>
        public Vector2 Move { get; private set; }

        public void SetMove(Vector2 move) { Move = Vector2.ClampMagnitude(move, 1f); }

        public ArPointerState GetPointer(int slot) { return pointers[slot]; }

        public void SetPointer(int slot, ArPointerState state) { pointers[slot] = state; }

        /// <summary>Sets the mission kind so keyboard / thumbstick input drives the right lever and the levers get their mode.</summary>
        public void SetActiveKind(ArMissionKind kind)
        {
            activeKind = kind;
            if (throttleLever != null)
            {
                if (kind == ArMissionKind.Cruise) throttleLever.SetMode(ArLeverMode.Bidirectional, new[] { -1f, 0f, 1f });
                else throttleLever.SetMode(ArLeverMode.Unidirectional, new[] { 0f, 0.5f, 4f / 6f, 5f / 6f, 1f });
            }
            if (brakeLever != null) brakeLever.SetMode(ArLeverMode.Unidirectional, new[] { 0f, 1f / 7f, 2f / 7f, 6f / 7f, 1f });
            ApplySettings();
        }

        /// <summary>Applies sensitivity and detent strength from the accessibility settings.</summary>
        public void ApplySettings()
        {
            if (settings == null) return;
            foreach (var l in new[] { throttleLever, brakeLever })
            {
                if (l == null) continue;
                l.sensitivity = settings.leverSensitivity;
                // Level 3 is judged on holding the -5 m/s^2 notch: a hand in a headset drifts more than the narrow snap allows
                l.strongDetents = settings.strongDetents || (l == brakeLever && activeKind == ArMissionKind.Landing);
            }
        }

        /// <summary>Resets all controls (new attempt).</summary>
        public void ResetControls()
        {
            if (throttleLever != null) throttleLever.ResetLever();
            if (brakeLever != null) brakeLever.ResetLever();
            if (alignmentStick != null) alignmentStick.SetValue(0f);
            axisPrimary = axisBrakeKey = axisLateral = 0f;
            command = ArRocketControlCommand.Idle;
        }

        /// <summary>Raises a discrete action (from any bridge or console button).</summary>
        public void Raise(ArControlAction action)
        {
            if (action == ArControlAction.None) return;
            LastAction = action;
            if (ActionTriggered != null) ActionTriggered(action);
        }

        /// <summary>Continuous input shared by keyboard and thumbstick: primary (W/Up = +1, S/Down = -1), brake key (B), lateral (D = +1).</summary>
        public void SetAxes(float primary, float brakeKey, float lateral)
        {
            axisPrimary = Mathf.Clamp(primary, -1f, 1f);
            axisBrakeKey = Mathf.Clamp(brakeKey, -1f, 1f);
            axisLateral = Mathf.Clamp(lateral, -1f, 1f);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (commandsEnabled)
            {
                if (activeKind == ArMissionKind.Landing)
                {
                    // Level 3: S / Down / B pull the brake, W / Up release it.
                    float rate = (-axisPrimary + axisBrakeKey) * BrakeLeverRate;
                    if (brakeLever != null) brakeLever.ApplyRate(rate, dt);
                }
                else if (throttleLever != null)
                {
                    throttleLever.ApplyRate(axisPrimary * KeyboardLeverRate, dt);
                }
                if (alignmentStick != null) alignmentStick.Drive(axisLateral);
            }
            Recompute();
        }

        /// <summary>Recomputes the command from the lever positions (also callable directly in tests).</summary>
        public void Recompute()
        {
            float throttle = throttleLever != null ? throttleLever.Value : 0f;
            float brake = brakeLever != null ? brakeLever.Value : 0f;
            float lateral = alignmentStick != null ? alignmentStick.Value : axisLateral;
            if (!commandsEnabled || !consoleInReach) { command = ArRocketControlCommand.Idle; return; }
            bool landing = activeKind == ArMissionKind.Landing;
            command = new ArRocketControlCommand(landing ? 0f : throttle, landing ? brake : 0f, landing ? lateral : 0f);
        }
    }
}
