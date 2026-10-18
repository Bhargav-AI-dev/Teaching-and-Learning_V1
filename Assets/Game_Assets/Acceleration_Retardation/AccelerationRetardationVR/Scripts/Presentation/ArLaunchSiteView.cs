using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Launch pad dressing: the mount clamps swing open when the lever passes the start detent. Static scenery otherwise.</summary>
    public sealed class ArLaunchSiteView : MonoBehaviour
    {
        public Transform[] clampGroups = new Transform[0];
        public float openAngle = 38f;
        public float openSpeed = 60f;

        bool open;
        float angle;

        public bool ClampsOpen { get { return open; } }

        public void SetClamps(bool released)
        {
            open = released;
        }

        void Update()
        {
            float target = open ? openAngle : 0f;
            if (Mathf.Approximately(angle, target)) return;
            angle = Mathf.MoveTowards(angle, target, openSpeed * Time.deltaTime);
            for (int i = 0; i < clampGroups.Length; i++)
            {
                if (clampGroups[i] == null) continue;
                Vector3 outward = new Vector3(clampGroups[i].localPosition.x, 0f, clampGroups[i].localPosition.z).normalized;
                clampGroups[i].localRotation = Quaternion.AngleAxis(angle, Vector3.Cross(Vector3.up, outward));
            }
        }
    }
}
