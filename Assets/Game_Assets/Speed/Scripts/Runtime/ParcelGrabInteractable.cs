// ParcelGrabInteractable: XRGrabInteractable for parcels. XRGrabInteractable caches the Rigidbody's isKinematic on grab
// and restores it on release; belt parcels are kinematic, which would kill the throw. Fix: in OnSelectEntering the
// parcel leaves its belt and becomes dynamic BEFORE base.OnSelectEntering caches the flag, so release restores a dynamic
// body and throwOnDetach works. Grabbing is allowed only in the grab zone (z <= 1.60) or while flying.
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SpeedParcelSort
{
    [RequireComponent(typeof(Parcel))]
    public class ParcelGrabInteractable : XRGrabInteractable
    {
        Parcel parcel;

        protected override void Awake()
        {
            parcel = GetComponent<Parcel>();
            base.Awake();
            movementType = MovementType.VelocityTracking;
            throwOnDetach = true;
            throwVelocityScale = 1.3f;
            throwSmoothingDuration = 0.25f;
            attachEaseInTime = 0.08f;
            useDynamicAttach = true;
        }

        public override bool IsSelectableBy(IXRSelectInteractor interactor)
        {
            if (parcel == null) parcel = GetComponent<Parcel>();
            return parcel != null && (parcel.CanGrab || isSelected) && base.IsSelectableBy(interactor);
        }

        protected override void OnSelectEntering(SelectEnterEventArgs args)
        {
            int hand = args.interactorObject != null && args.interactorObject.handedness == InteractorHandedness.Left ? 0 : 1;
            if (!isSelected)
            {
                parcel.BeginHold(hand, true, args.interactorObject as Object);
                var body = GetComponent<Rigidbody>();
                body.isKinematic = false;   // must happen before base caches m_WasKinematic
            }
            base.OnSelectEntering(args);
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            if (!isSelected && parcel.state == ParcelState.Held) parcel.Release(Vector3.zero, false);
        }
    }
}