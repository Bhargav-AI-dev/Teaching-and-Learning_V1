using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>
    /// White procedural gloves. With XR controllers tracked they follow the controllers (the visuals never replace the tracked
    /// interaction logic); otherwise each glove rests on its lever handle and follows the lever.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class ArProceduralHandView : MonoBehaviour
    {
        public ArControlInputRouter router;
        public Transform leftGlove;
        public Transform rightGlove;
        public Transform leftController;
        public Transform rightController;
        public Transform leftRest;
        public Transform rightRest;
        public Vector3 controllerOffset = new Vector3(0f, -0.02f, 0.06f);
        public float followSpeed = 30f;

        public bool LeftFollowsController { get; private set; }
        public bool RightFollowsController { get; private set; }

        public void SetRests(Transform left, Transform right) { leftRest = left; rightRest = right; }

        void LateUpdate()
        {
            Place(leftGlove, leftController, leftRest, 0, out bool l);
            Place(rightGlove, rightController, rightRest, 1, out bool r);
            LeftFollowsController = l; RightFollowsController = r;
        }

        void Place(Transform glove, Transform controller, Transform rest, int hand, out bool followingController)
        {
            followingController = false;
            if (glove == null) return;
            bool xr = router != null && router.GetPointer(hand).Active && controller != null;
            if (xr)
            {
                followingController = true;
                glove.position = controller.TransformPoint(controllerOffset);
                glove.rotation = controller.rotation;
                return;
            }
            if (rest == null) return;
            float k = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
            glove.position = Vector3.Lerp(glove.position, rest.position, k);
            glove.rotation = Quaternion.Slerp(glove.rotation, rest.rotation, k);
        }
    }
}
