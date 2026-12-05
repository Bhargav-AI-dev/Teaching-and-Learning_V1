using UnityEngine;

namespace TeachingAndLearning.VRLaunch
{
    /// <summary>
    /// The steadied ray pose of a Quest controller. Follows the raw aim-pose transform (<see cref="target"/>, a sibling under the same
    /// parent) exactly in position; its rotation filters out hand tremor while a deliberate turn follows at once, the same rule as the
    /// XRI rig's stabilized attach (angle stabilization 20) and the Acceleration_Retardation ray. Lesson scripts that read their ray
    /// from a controller transform get this pose. Runs before the lessons' Update; the pose is kept in parent space so the rig can
    /// walk or turn later in the frame without the ray lagging behind the hand.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class QuestRayAim : MonoBehaviour
    {
        public Transform target;
        [Tooltip("Turns smaller than this (degrees per frame) are eased, larger ones follow at once.")]
        public float angleStabilization = 20f;

        Quaternion rotation;
        bool started;

        void OnEnable() { started = false; }

        void Update() { Follow(); }

        public void Follow()
        {
            if (target == null) return;
            bool siblings = target.parent == transform.parent;
            var pos = siblings ? target.localPosition : target.position;
            var rot = siblings ? target.localRotation : target.rotation;
            if (!started) { rotation = rot; started = true; }
            else
            {
                float angle = Quaternion.Angle(rotation, rot);
                float follow = angleStabilization > 0f ? Mathf.Clamp01(angle / angleStabilization) : 1f;
                // never slower than a short ease, so the ray settles on the exact aim when the hand is still
                follow = Mathf.Max(follow, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
                rotation = Quaternion.Slerp(rotation, rot, follow);
            }
            if (siblings) transform.SetLocalPositionAndRotation(pos, rotation);
            else transform.SetPositionAndRotation(pos, rotation);
        }
    }
}
