using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>
    /// Desktop block handling on a workspace plane just in front of the board: press-drag-release, or click to pick up and
    /// click again to place. Release uses the same snap/socket rules as XR.
    /// </summary>
    public sealed class EomDesktopBlockDrag : MonoBehaviour
    {
        public EomBlockSnapController snap;
        public Transform workspace;
        public float planeOffset = 0.06f;
        public float clickSeconds = 0.25f;
        EomSymbolBlock held;
        float downTime;
        bool sticky;
        int grabFrame;

        public EomSymbolBlock Held { get { return held != null && held.HeldBy == 2 ? held : null; } }

        public void Cancel()
        {
            if (held != null && held.HeldBy == 2 && snap != null) snap.Cancel(held);
            held = null; sticky = false;
        }

        public Vector3 PlanePoint(Ray ray)
        {
            if (workspace == null) return ray.GetPoint(1f);
            var plane = new Plane(workspace.forward, workspace.position - workspace.forward * planeOffset);
            float enter;
            return plane.Raycast(ray, out enter) ? ray.GetPoint(enter) : ray.GetPoint(1f);
        }

        /// <summary>Returns true when the pointer event was used for block handling.</summary>
        public bool Process(EomPointerState p, EomSymbolBlock under)
        {
            if (Held == null)
            {
                held = null;
                if (!p.TriggerDown || under == null || snap == null || !snap.Grab(under, 2)) return false;
                held = under; downTime = Time.unscaledTime; sticky = false; grabFrame = Time.frameCount;
                Drag(p);
                return true;
            }
            Drag(p);
            if (Time.frameCount == grabFrame) return true;
            if (p.TriggerUp && !sticky)
            {
                if (Time.unscaledTime - downTime < clickSeconds) sticky = true;
                else { snap.Release(held); held = null; }
                return true;
            }
            if (p.TriggerDown && sticky) { snap.Release(held); held = null; sticky = false; return true; }
            return true;
        }

        void Drag(EomPointerState p)
        {
            if (held == null || snap == null) return;
            snap.Move(held, PlanePoint(p.Ray), workspace != null ? workspace.rotation : held.transform.rotation);
        }
    }
}