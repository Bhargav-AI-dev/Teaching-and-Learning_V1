// XRHandInput: IHandInput for real controllers. Reads select (grip) and activate (trigger) values from the Near-Far
// interactors to pose the gloves, reports held parcels, and sends haptic impulses to the right controller.
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SpeedParcelSort
{
    public class XRHandInput : MonoBehaviour, IHandInput
    {
        public XRBaseInputInteractor left, right;
        public GloveHandPose leftGlove, rightGlove;

        public bool Active { get { return isActiveAndEnabled; } }

        XRBaseInputInteractor Get(int hand) { return hand == 0 ? left : right; }

        public Vector3 HandPosition(int hand)
        {
            var i = Get(hand);
            return i ? i.transform.position : Vector3.zero;
        }

        public Parcel HeldParcel(int hand)
        {
            var i = Get(hand);
            if (i == null || !i.hasSelection) return null;
            var sel = i.firstInteractableSelected;
            return sel != null ? sel.transform.GetComponent<Parcel>() : null;
        }

        public void Haptic(int hand, float amplitude, float duration)
        {
            var i = Get(hand);
            if (i) i.SendHapticImpulse(amplitude, duration);
        }

        void Update()
        {
            Pose(left, leftGlove);
            Pose(right, rightGlove);
        }

        static void Pose(XRBaseInputInteractor i, GloveHandPose g)
        {
            if (i == null || g == null) return;
            float gripV = i.selectInput != null ? i.selectInput.ReadValue() : 0f;
            float trigV = i.activateInput != null ? i.activateInput.ReadValue() : 0f;
            if (i.hasSelection) gripV = trigV = 1f;
            g.grip = gripV;
            g.trigger = trigV;
        }
    }
}