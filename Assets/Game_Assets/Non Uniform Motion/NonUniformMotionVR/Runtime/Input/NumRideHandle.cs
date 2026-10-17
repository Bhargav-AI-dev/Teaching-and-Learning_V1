using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// A safety handle. While the matching grip is held (always on desktop) the glove rests on the handle like the
    /// reference picture; otherwise the controller hand is free. Holding is never required for success.
    /// </summary>
    public sealed class NumRideHandle : MonoBehaviour
    {
        public bool left;
        public NumInputRouter router;
        public Transform gloveOnHandle;
        public Transform controllerHand;

        public bool Held { get; private set; }

        void LateUpdate()
        {
            var src = router != null ? router.Active : null;
            bool held = src != null && src.GripHeld(left) && (src.IsXR == false || controllerHand == null || Vector3.Distance(controllerHand.position, transform.position) < 0.35f);
            Held = held;
            bool show = src != null && (src.IsXR ? held : true);
            if (gloveOnHandle != null && gloveOnHandle.gameObject.activeSelf != show) gloveOnHandle.gameObject.SetActive(show);
            if (controllerHand != null && src != null && src.IsXR)
            {
                bool showFree = !held;
                if (controllerHand.gameObject.activeSelf != showFree) controllerHand.gameObject.SetActive(showFree);
            }
        }
    }
}