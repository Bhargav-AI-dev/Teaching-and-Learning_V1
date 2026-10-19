using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Shared grab/release rules for XR hands and the desktop mouse. While a block is held the nearest free socket in
    /// range shows a neutral hover (it never reveals correctness). On release the block atomically claims that socket,
    /// otherwise it returns to its tray cell.
    /// </summary>
    public sealed class EomBlockSnapController : MonoBehaviour
    {
        public List<EomEquationSocket> sockets = new List<EomEquationSocket>();
        public List<EomSymbolBlock> blocks = new List<EomSymbolBlock>();
        public EomGameConfig config;
        public EomComfortSettings comfort;
        public EomProceduralAudio audioFx;
        public EomHapticFeedback haptics;

        public int Releases { get; private set; }
        public int Placements { get; private set; }

        public float Radius
        {
            get
            {
                float basic = config != null ? config.snapRadius : 0.11f;
                float assist = config != null ? config.snapAssistRadius : 0.2f;
                return comfort != null && !comfort.snapAssist ? basic : assist;
            }
        }

        public EomEquationSocket FindTarget(Vector3 position)
        {
            EomEquationSocket best = null;
            float bestD = Radius;
            foreach (var s in sockets)
            {
                if (s == null || !s.Available) continue;
                float d = Vector3.Distance(position, s.transform.position);
                if (d <= bestD) { best = s; bestD = d; }
            }
            return best;
        }

        public EomSymbolBlock NearestGrabbable(Vector3 position, float radius)
        {
            EomSymbolBlock best = null;
            float bestD = radius;
            foreach (var b in blocks)
            {
                if (b == null || !b.Interactable || b.HeldBy >= 0) continue;
                float d = Vector3.Distance(position, b.transform.position);
                if (d <= bestD) { best = b; bestD = d; }
            }
            return best;
        }

        public bool Grab(EomSymbolBlock b, int slot)
        {
            if (b == null || !b.BeginHold(slot)) return false;
            if (haptics != null) haptics.Pulse(slot, 0.25f, 0.04f);
            return true;
        }

        public void Move(EomSymbolBlock b, Vector3 position, Quaternion rotation) { if (b != null) b.MoveHeld(position, rotation); }

        /// <summary>Ends a hold; returns true when the block was placed in a socket.</summary>
        public bool Release(EomSymbolBlock b)
        {
            if (b == null || b.HeldBy < 0) return false;
            int slot = b.HeldBy;
            b.EndHold();
            Releases++;
            var s = FindTarget(b.transform.position);
            if (s != null && s.TryClaim(b))
            {
                Placements++;
                if (audioFx != null) audioFx.Play(EomSound.Snap);
                if (haptics != null) haptics.Pulse(slot, 0.5f, 0.06f);
                return true;
            }
            b.ReturnHome();
            return false;
        }

        /// <summary>Releases without placing (pause, recovery).</summary>
        public void Cancel(EomSymbolBlock b)
        {
            if (b == null) return;
            b.EndHold();
            b.ReturnHome();
        }

        public void CancelAllHolds()
        {
            foreach (var b in blocks) if (b != null && b.HeldBy >= 0) Cancel(b);
        }

        void LateUpdate()
        {
            EomEquationSocket hoverA = null, hoverB = null;
            foreach (var b in blocks)
            {
                if (b == null || b.HeldBy < 0) continue;
                var t = FindTarget(b.transform.position);
                if (hoverA == null) hoverA = t; else hoverB = t;
            }
            foreach (var s in sockets) if (s != null) s.SetHover(s == hoverA || s == hoverB);
        }
    }
}