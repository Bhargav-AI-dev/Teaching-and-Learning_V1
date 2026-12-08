// GripPoseVisual: holds a Quest controller model on the controller's grip pose. The XR rig's controllers follow the aim
// pose (the ray), but the Quest 2 model is laid out for the grip pose, so on the aim pose it would sit tilted and pushed
// forward in the hand. Each frame the model is placed at the device's grip pose in the same tracking space as the
// controller; with no grip pose available it stays on the controller.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;

namespace SpeedParcelSort
{
    [DefaultExecutionOrder(200)]
    public class GripPoseVisual : MonoBehaviour
    {
        public bool left;

        TrackedPoseDriver driver;

        void OnEnable()
        {
            driver = GetComponentInParent<TrackedPoseDriver>();
            Application.onBeforeRender += Place;
        }

        void OnDisable() { Application.onBeforeRender -= Place; }
        void LateUpdate() { Place(); }

        /// <summary>The device that moves the controller (over Link XRController.leftHand can name a different one).</summary>
        InputDevice Device()
        {
            var a = driver != null ? driver.positionInput.action : null;
            if (a != null)
                foreach (var c in a.controls)
                    if (c.device is XRController && c.device.added) return c.device;
            return left ? XRController.leftHand : XRController.rightHand;
        }

        void Place()
        {
            var device = Device();
            var space = transform.parent != null ? transform.parent.parent : null;   // controller -> Camera Offset
            var pos = device != null ? device.TryGetChildControl<Vector3Control>("devicePosition") : null;
            var rot = device != null ? device.TryGetChildControl<QuaternionControl>("deviceRotation") : null;
            if (space == null || pos == null || rot == null || rot.ReadValue() == default(Quaternion))
            {
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
                return;
            }
            transform.SetPositionAndRotation(space.TransformPoint(pos.ReadValue()), space.rotation * rot.ReadValue());
        }
    }
}
