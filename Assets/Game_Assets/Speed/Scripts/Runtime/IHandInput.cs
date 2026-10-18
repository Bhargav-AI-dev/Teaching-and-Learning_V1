// IHandInput: the only way game logic talks to hands. Implemented by XRHandInput (controllers) and MouseHandInput
// (desktop "mouse hand"). hand 0 = left, 1 = right.
using UnityEngine;

namespace SpeedParcelSort
{
    public interface IHandInput
    {
        bool Active { get; }
        Vector3 HandPosition(int hand);
        Parcel HeldParcel(int hand);
        void Haptic(int hand, float amplitude, float duration);
    }
}