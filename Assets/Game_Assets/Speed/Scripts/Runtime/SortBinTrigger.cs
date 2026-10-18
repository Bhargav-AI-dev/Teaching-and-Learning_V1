// SortBinTrigger: sits on the bin's trigger collider (a child object) and forwards trigger contacts to its SortBin,
// because Unity sends OnTrigger messages only to the trigger's own GameObject (and the rigidbody's).
using UnityEngine;

namespace SpeedParcelSort
{
    [RequireComponent(typeof(Collider))]
    public class SortBinTrigger : MonoBehaviour
    {
        public SortBin bin;
        void OnTriggerEnter(Collider other) { if (bin) bin.HandleContact(other); }
        void OnTriggerStay(Collider other) { if (bin) bin.HandleContact(other); }
    }
}