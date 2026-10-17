using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>
    /// Soft invisible walls 1 m beyond each edge of the active path. When the head goes further, the rig is
    /// eased back, the controllers buzz gently and a "Stay on the path" subtitle appears.
    /// </summary>
    public sealed class PathFollowGuide : MonoBehaviour
    {
        public Transform rig;
        public Transform head;
        public DDPath path;
        public float edgeMargin = 1.0f;
        public InstructorVoice voice;
        public OdometerTracker odometer;
        public bool active;
        float lastWarning = -10f;
        public int Pushes { get; private set; }

        public void Follow(DDPath newPath) { path = newPath; active = newPath != null; }
        public void Stop() { active = false; }

        void LateUpdate()
        {
            if (!active || path == null || rig == null || head == null) return;
            var p = head.position;
            float s = path.Project(p, out float lateral);
            float limit = path.width * 0.5f + edgeMargin;
            if (lateral <= limit) return;
            var onPath = path.PointAt(s);
            var outward = DDPath.Flat(p - onPath).normalized;
            var target = onPath + outward * limit;
            var push = DDPath.Flat(target - p);
            rig.position += push;
            if (odometer != null) odometer.Rebase(head.position);
            Pushes++;
            if (Time.time - lastWarning > 3f)
            {
                lastWarning = Time.time;
                if (voice != null) voice.Say("Stay on the path", 2f);
                DDXRRigSetup.Haptic(0.3f, 0.1f);
            }
        }
    }
}
