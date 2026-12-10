using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Controller buttons from the lesson's own action asset (Input/SkyBridge.inputactions, OpenXR controller usages,
    /// either hand): primary (A/X) = Confirm, secondary (B/Y) = Back/Delete, menu = Pause, thumbstick flick = the
    /// option above / below. The asset's tracking and UI press actions, used by the rig's pose drivers and ray
    /// interactors, are enabled here too.
    /// </summary>
    public sealed class SkyBridgeXRInputSource : MonoBehaviour, ISkyBridgeInputSource
    {
        const float FlickOn = 0.6f, FlickOff = 0.3f;

        public InputActionAsset actions;
        public bool xrActive;

        InputAction primary, secondary, menu, navigate;
        bool stickHeld;

        public bool SourceActive => xrActive;

        void OnEnable()
        {
            if (actions == null) return;
            actions.Enable();
            var map = actions.FindActionMap("SkyBridge Interaction");
            if (map == null) return;
            primary = map.FindAction("Primary");
            secondary = map.FindAction("Secondary");
            menu = map.FindAction("Menu");
            navigate = map.FindAction("Navigate");
        }

        void OnDisable()
        {
            if (actions != null) actions.Disable();
        }

        public void Poll(List<SkyBridgeCommand> commands)
        {
            if (primary != null && primary.WasPressedThisFrame()) commands.Add(SkyBridgeCommand.Confirm);
            if (secondary != null && secondary.WasPressedThisFrame()) commands.Add(SkyBridgeCommand.Back);
            if (menu != null && menu.WasPressedThisFrame()) commands.Add(SkyBridgeCommand.Pause);
            PollStick(commands);
        }

        // one step per flick: the stick must come back near the centre before the next step
        void PollStick(List<SkyBridgeCommand> commands)
        {
            if (navigate == null) return;
            Vector2 v = navigate.ReadValue<Vector2>();
            float m = Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y));
            if (stickHeld) { if (m < FlickOff) stickHeld = false; return; }
            if (m < FlickOn) return;
            stickHeld = true;
            // the options are stacked top to bottom: down or right is the next one
            bool next = Mathf.Abs(v.y) >= Mathf.Abs(v.x) ? v.y < 0f : v.x > 0f;
            commands.Add(next ? SkyBridgeCommand.Next : SkyBridgeCommand.Previous);
        }
    }
}
