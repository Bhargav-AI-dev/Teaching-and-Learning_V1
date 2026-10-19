using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Lost-block safety net: any block that is not held, not socketed and not at home glides back. Never duplicates blocks.</summary>
    public sealed class EomBlockRecovery : MonoBehaviour
    {
        public EomBlockSnapController snap;
        public float minY = -2f;
        public int Recovered { get; private set; }

        void Update()
        {
            if (snap == null) return;
            foreach (var b in snap.blocks)
            {
                if (b == null || b.HeldBy >= 0 || b.CurrentSocket != null || b.Returning) continue;
                if (b.transform.position.y < minY) { b.ReturnHome(true); Recovered++; }
                else if ((b.transform.position - b.HomePosition).sqrMagnitude > 1e-5f) { b.ReturnHome(); Recovered++; }
            }
        }

        /// <summary>Recover command: every block that is not in a socket goes home (held ones are let go first).</summary>
        public int RecoverAll()
        {
            int n = 0;
            if (snap == null) return 0;
            foreach (var b in snap.blocks)
            {
                if (b == null || b.CurrentSocket != null) continue;
                if (b.HeldBy >= 0) snap.Cancel(b); else b.ReturnHome(true);
                n++;
            }
            Recovered += n;
            return n;
        }
    }
}