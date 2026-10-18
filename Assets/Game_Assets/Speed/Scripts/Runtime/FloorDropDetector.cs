// FloorDropDetector: marks the warehouse floor collider. A released parcel resting on it for 1.5 s is reported as
// Dropped by Parcel.OnCollisionStay (costs -3 in a sorting round, counted once).
using UnityEngine;

namespace SpeedParcelSort
{
    public class FloorDropDetector : MonoBehaviour
    {
        public float restSeconds = 1.5f;
    }
}