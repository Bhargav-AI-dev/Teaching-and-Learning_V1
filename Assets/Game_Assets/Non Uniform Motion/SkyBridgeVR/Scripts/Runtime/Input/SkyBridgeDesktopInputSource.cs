using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Desktop testing fallback (not the intended experience): number keys, '.' or ',', Backspace, Enter/Space to
    /// confirm, Escape or P to pause, and right-mouse drag to look around. Mouse clicks on the world UI go through
    /// the EventSystem. Active only when no headset is in use.
    /// </summary>
    public sealed class SkyBridgeDesktopInputSource : MonoBehaviour, ISkyBridgeInputSource
    {
        public Transform cameraTransform;
        public float lookSpeed = 0.15f;
        public bool desktopActive;

        float yaw, pitch;

        public bool SourceActive => desktopActive;

        public void Activate(bool on, float eyeHeight)
        {
            desktopActive = on;
            if (on && cameraTransform != null)
            {
                cameraTransform.localPosition = new Vector3(0f, eyeHeight, 0f);
                pitch = 8f;
                yaw = 0f;
                cameraTransform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            }
        }

        public void Poll(List<SkyBridgeCommand> commands)
        {
            var k = Keyboard.current;
            if (k != null)
            {
                for (int d = 0; d <= 9; d++)
                {
                    var key = k[(Key)((int)Key.Digit0 + d)];
                    var pad = k[(Key)((int)Key.Numpad0 + d)];
                    if ((key != null && key.wasPressedThisFrame) || (pad != null && pad.wasPressedThisFrame)) commands.Add(SkyBridgeCommand.Digit0 + d);
                }
                if (k.periodKey.wasPressedThisFrame || k.commaKey.wasPressedThisFrame || k.numpadPeriodKey.wasPressedThisFrame) commands.Add(SkyBridgeCommand.Decimal);
                if (k.backspaceKey.wasPressedThisFrame || k.deleteKey.wasPressedThisFrame) commands.Add(SkyBridgeCommand.Delete);
                if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) commands.Add(SkyBridgeCommand.Confirm);
                if (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame) commands.Add(SkyBridgeCommand.Pause);
                if (k.upArrowKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) commands.Add(SkyBridgeCommand.Previous);
                if (k.downArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) commands.Add(SkyBridgeCommand.Next);
            }
            Look();
        }

        void Look()
        {
            var m = Mouse.current;
            if (m == null || cameraTransform == null || !m.rightButton.isPressed) return;
            Vector2 d = m.delta.ReadValue();
            yaw += d.x * lookSpeed;
            pitch = Mathf.Clamp(pitch - d.y * lookSpeed, -70f, 70f);
            cameraTransform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
