using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>Celebratory confetti burst (level complete). Soft colours, slow fall, no flashing.</summary>
    public sealed class NSConfetti : MonoBehaviour
    {
        public ParticleSystem system;
        public int count = 160;

        public void Burst(Vector3 position)
        {
            if (system == null) return;
            system.transform.position = position;
            system.Emit(count);
        }
    }
}
