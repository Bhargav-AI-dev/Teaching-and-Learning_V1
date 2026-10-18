// RollerSpinner: purely visual end roller, spinning at omega = v / r so its surface matches the belt.
using UnityEngine;

namespace SpeedParcelSort
{
    public class RollerSpinner : MonoBehaviour
    {
        public float radius = 0.05f;
        public Vector3 localAxis = Vector3.right;
        float v;

        public void SetSurfaceSpeed(float metresPerSecond) { v = metresPerSecond; }

        void Update()
        {
            if (v <= 0f) return;
            float degPerSec = v / radius * Mathf.Rad2Deg;
            transform.Rotate(localAxis, -degPerSec * Time.deltaTime, Space.Self);
        }
    }
}