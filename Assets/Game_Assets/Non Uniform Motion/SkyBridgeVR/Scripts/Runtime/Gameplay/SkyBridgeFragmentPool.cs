using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>A fixed set of visual-only debris blocks (no colliders, no rigidbodies) animated by script: they fall
    /// with gravity and tumble, then hide. Bounded and allocation-free.</summary>
    public sealed class SkyBridgeFragmentPool : MonoBehaviour
    {
        public Transform[] fragments = new Transform[0];
        public float gravity = 9.81f;
        public float hideBelow = -60f;

        Vector3[] velocity;
        Vector3[] spin;
        int used;

        public int Capacity => fragments.Length;
        public int Active => used;

        void Awake() { Allocate(); }

        void Allocate()
        {
            if (velocity == null || velocity.Length != fragments.Length)
            {
                velocity = new Vector3[fragments.Length];
                spin = new Vector3[fragments.Length];
            }
        }

        public bool Spawn(Vector3 worldPosition, Vector3 size, Vector3 v, Vector3 angularDegrees)
        {
            Allocate();
            if (used >= fragments.Length) return false;
            var f = fragments[used];
            f.position = worldPosition;
            f.rotation = Quaternion.identity;
            f.localScale = size;
            f.gameObject.SetActive(true);
            velocity[used] = v;
            spin[used] = angularDegrees;
            used++;
            return true;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            for (int i = 0; i < used; i++)
            {
                var f = fragments[i];
                if (!f.gameObject.activeSelf) continue;
                velocity[i].y -= gravity * dt;
                f.position += velocity[i] * dt;
                f.Rotate(spin[i] * dt, Space.Self);
                if (f.position.y < hideBelow) f.gameObject.SetActive(false);
            }
        }

        public void Clear()
        {
            foreach (var f in fragments) if (f != null && f.gameObject.activeSelf) f.gameObject.SetActive(false);
            used = 0;
        }
    }
}
