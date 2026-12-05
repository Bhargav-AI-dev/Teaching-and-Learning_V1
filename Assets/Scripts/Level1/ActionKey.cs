using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

namespace NumberLinePlayground.Level1
{
    /// <summary>
    /// The lesson's action button (pick up / put down the nearest sphere, declare a side, confirm a concept step):
    /// G on the keyboard, A or X on a Quest controller. The XR rig uses grip, trigger and the thumbsticks only, so the
    /// face buttons are free. Without this the side and concept steps could only be done from a keyboard, which a
    /// learner in a headset cannot reach.
    /// </summary>
    public static class ActionKey
    {
        /// <summary>The button to name in on-screen text: A in a headset, G on the desktop.</summary>
        public static string Name => XRSettings.isDeviceActive ? "A" : "G";

        public static bool PressedThisFrame()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.gKey.wasPressedThisFrame) return true;
            return Primary(XRController.rightHand) || Primary(XRController.leftHand);
        }

        /// <summary>Text written for the keyboard ("press G") with the button the learner actually has.</summary>
        public static string Say(string text) => text == null ? null : text.Replace("press G", "press " + Name);

        static bool Primary(XRController controller)
        {
            var button = controller != null ? controller.TryGetChildControl<ButtonControl>("primaryButton") : null;
            return button != null && button.wasPressedThisFrame;
        }
    }
}
