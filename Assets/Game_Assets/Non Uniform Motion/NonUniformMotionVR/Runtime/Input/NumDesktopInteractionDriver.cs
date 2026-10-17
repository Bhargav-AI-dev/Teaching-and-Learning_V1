using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Desktop fallback without a headset: mouse aims (hold right button to look around), left click selects,
    /// 1-4 answer, Space start/confirm, P pause, R recenter, G large graph, Z/X/C tag a section, E emergency stop.
    /// </summary>
    public sealed class NumDesktopInteractionDriver : NumInputSource
    {
        public Camera viewCamera;
        public Transform lookPivot;
        public float lookSpeed = 0.15f;
        public float startPitch = 14f;
        public float startYaw;
        public Vector2 pitchLimits = new Vector2(-60f, 70f);
        public GameObject desktopHands;

        float yaw, pitch;
        bool pressed;

        public override bool Available => true;
        public override bool IsXR => false;
        public override bool PointerAvailable => viewCamera != null && Mouse.current != null;
        public override Ray PointerRay => viewCamera != null && Mouse.current != null ? viewCamera.ScreenPointToRay(Mouse.current.position.ReadValue()) : default;
        public override bool PointerPressed => pressed;

        public void ResetLook()
        {
            yaw = startYaw;
            pitch = startPitch;
            Apply();
        }

        public override void SetActiveMode(bool active)
        {
            if (desktopHands != null) desktopHands.SetActive(active);
            if (active) ResetLook();
            else if (lookPivot != null) lookPivot.localRotation = Quaternion.identity;
        }

        void Apply()
        {
            if (lookPivot != null) lookPivot.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        public override void Poll(List<NumInteractionCommand> commands)
        {
            pressed = false;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    yaw = Mathf.Clamp(yaw + d.x * lookSpeed, -120f, 120f);
                    pitch = Mathf.Clamp(pitch - d.y * lookSpeed, pitchLimits.x, pitchLimits.y);
                    Apply();
                }
                pressed = mouse.leftButton.wasPressedThisFrame;
            }
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) commands.Add(NumInteractionCommand.StartConfirm);
            if (kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) commands.Add(NumInteractionCommand.Pause);
            if (kb.rKey.wasPressedThisFrame) { ResetLook(); commands.Add(NumInteractionCommand.Recenter); }
            if (kb.gKey.wasPressedThisFrame) commands.Add(NumInteractionCommand.ToggleGraph);
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) commands.Add(NumInteractionCommand.Answer1);
            if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) commands.Add(NumInteractionCommand.Answer2);
            if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) commands.Add(NumInteractionCommand.Answer3);
            if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) commands.Add(NumInteractionCommand.Answer4);
            if (kb.zKey.wasPressedThisFrame) commands.Add(NumInteractionCommand.TagSpeedingUp);
            if (kb.xKey.wasPressedThisFrame) commands.Add(NumInteractionCommand.TagSlowingDown);
            if (kb.cKey.wasPressedThisFrame) commands.Add(NumInteractionCommand.TagSameSpeedTurning);
            if (kb.eKey.wasPressedThisFrame) commands.Add(NumInteractionCommand.EmergencyStop);
            if (kb.oKey.wasPressedThisFrame) commands.Add(NumInteractionCommand.ComfortMenu);
        }

        public override bool GripHeld(bool left) { return true; }
    }
}