using UnityEngine;

namespace TeachingAndLearning.VelocityVR
{
    /// <summary>
    /// Moves only its own secondary camera to a point behind and above the selected train, blending when the
    /// selection changes. It has no reference to the XR rig or the headset camera.
    /// </summary>
    public sealed class VelocityTrainFollowCameraRig : MonoBehaviour
    {
        [SerializeField] VelocityTrainRegistry registry;
        [SerializeField] Transform cameraTransform;
        [SerializeField] float behindMetres = 26f;
        [SerializeField] float aboveMetres = 9f;
        [SerializeField] float lookAheadMetres = 14f;
        [SerializeField] float blendSeconds = 0.6f;

        Vector3 velocity;

        public Transform CameraTransform => cameraTransform;

        void LateUpdate()
        {
            if (registry == null || cameraTransform == null) return;
            var train = registry.Selected;
            if (train == null || train.Rail == null) return;
            float k = train.Rail.WorldUnitsPerMetre;
            Vector3 heading = train.Rail.PositiveDirection * train.DirectionSign;
            Vector3 desired = train.transform.position - heading * behindMetres * k + Vector3.up * aboveMetres * k;
            Vector3 focus = train.transform.position + heading * lookAheadMetres * k;
            cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, desired, ref velocity, blendSeconds * 0.5f, Mathf.Infinity, Time.unscaledDeltaTime);
            Vector3 look = focus - cameraTransform.position;
            if (look.sqrMagnitude > 1e-6f) cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, Quaternion.LookRotation(look, Vector3.up), 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
        }
    }
}